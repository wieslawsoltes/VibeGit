using Ledger.Core;
using Ledger.Infrastructure;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Ledger.Git;

public sealed class GitReadService
{
    private readonly ProcessRunner _processRunner;
    private readonly ILogger<GitReadService> _logger;
    private readonly ConcurrentDictionary<string, BranchMetaCacheEntry> _branchMetaCache = new(StringComparer.OrdinalIgnoreCase);

    public GitReadService(ProcessRunner processRunner, ILogger<GitReadService> logger)
    {
        _processRunner = processRunner;
        _logger = logger;
    }

    public async Task<bool> ValidateRepoAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "rev-parse", "--show-toplevel");
        return result.ExitCode == 0 && !string.IsNullOrWhiteSpace(result.StandardOutput);
    }

    public Task<IReadOnlyList<BranchInfo>> GetBranchesAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        return GetBranchesWithMetadataAsync(repoPath, cancellationToken);
    }

    public Task<IReadOnlyList<BranchInfo>> GetBranchesBasicAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        return BuildBranchListAsync(repoPath, includeMetadata: false, cancellationToken);
    }

    public Task<IReadOnlyList<BranchInfo>> GetBranchesWithMetadataAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        return BuildBranchListAsync(repoPath, includeMetadata: true, cancellationToken);
    }

    private async Task<IReadOnlyList<BranchInfo>> BuildBranchListAsync(
        string repoPath,
        bool includeMetadata,
        CancellationToken cancellationToken)
    {
        // Run both commands in parallel for better performance
        var branchTask = RunGitAsync(repoPath, cancellationToken, "branch", "-a", "-v");
        var mergedTask = GetMergedBranchesAsync(repoPath, cancellationToken);
        
        await Task.WhenAll(branchTask, mergedTask);
        
        var result = branchTask.Result;
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load branches: {Error}", result.StandardError);
            return Array.Empty<BranchInfo>();
        }

        var mergedBranches = mergedTask.Result;
        var remoteNames = new HashSet<string>(
            SplitLines(result.StandardOutput)
                .Select(line => line.TrimStart())
                .Where(line => line.StartsWith("remotes/", StringComparison.Ordinal))
                .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty)
                .Where(name => !string.IsNullOrWhiteSpace(name)),
            StringComparer.OrdinalIgnoreCase);

        // Parse branches first without dates
        var branchData = new List<(string Name, bool IsCurrent, string Commit, string Subject, bool IsRemote, bool IsMerged, bool IsLocalOnly)>();
        var lines = SplitLines(result.StandardOutput);
        foreach (var raw in lines)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var line = raw.TrimStart();
            var isCurrent = raw.StartsWith('*');
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                continue;
            }

            var name = parts[0];
            var commit = parts.Length > 1 ? parts[1] : string.Empty;
            var subject = parts.Length > 2 ? string.Join(' ', parts.Skip(2)) : string.Empty;
            var isRemote = name.StartsWith("remotes/", StringComparison.Ordinal);
            var isMerged = mergedBranches.Contains(name, StringComparer.OrdinalIgnoreCase);
            var isLocalOnly = !isRemote && !remoteNames.Contains($"remotes/origin/{name}");

            branchData.Add((name, isCurrent, commit, subject, isRemote, isMerged, isLocalOnly));
        }

        if (!includeMetadata)
        {
            var basicBranches = new List<BranchInfo>(branchData.Count);
            foreach (var b in branchData)
            {
                basicBranches.Add(new BranchInfo(
                    b.Name,
                    b.IsCurrent,
                    b.IsRemote,
                    b.IsMerged,
                    b.IsLocalOnly,
                    b.Commit,
                    b.Subject,
                    null,
                    null,
                    0));
            }

            return basicBranches;
        }

        // Batch fetch branch metadata in parallel (limit concurrency to avoid overwhelming git)
        var semaphore = new SemaphoreSlim(8); // Max 8 concurrent git calls
        var metaTasks = new Task<BranchMeta>[branchData.Count];
        for (var index = 0; index < branchData.Count; index++)
        {
            var branch = branchData[index];
            if (TryGetCachedBranchMeta(repoPath, branch.Name, branch.Commit, out var cached))
            {
                metaTasks[index] = Task.FromResult(cached);
                continue;
            }

            metaTasks[index] = FetchBranchMetaAsync(repoPath, branch.Name, branch.Commit, semaphore, cancellationToken);
        }

        var metas = await Task.WhenAll(metaTasks);

        // Build final branch list
        var branches = new List<BranchInfo>(branchData.Count);
        for (int i = 0; i < branchData.Count; i++)
        {
            var b = branchData[i];
            var meta = metas[i];
            branches.Add(new BranchInfo(
                b.Name,
                b.IsCurrent,
                b.IsRemote,
                b.IsMerged,
                b.IsLocalOnly,
                b.Commit,
                b.Subject,
                meta.LastCommitDate,
                meta.FirstCommitDate,
                meta.CommitCount));
        }

        return branches;
    }

    public async Task<IReadOnlyList<WorktreeInfo>> GetWorktreesAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "worktree", "list", "--porcelain");
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load worktrees: {Error}", result.StandardError);
            return Array.Empty<WorktreeInfo>();
        }

        var entries = ParseWorktreeEntries(result.StandardOutput, repoPath);
        
        // Load stats and dates for all worktrees in parallel
        var semaphore = new SemaphoreSlim(4); // Limit concurrent git calls
        var worktreeTasks = entries.Select(async entry =>
        {
            await semaphore.WaitAsync(cancellationToken);
            try
            {
                var statsTask = GetWorktreeStatsAsync(entry.Path, cancellationToken);
                var dateTask = GetLastCommitDateForPathAsync(entry.Path, cancellationToken);
                await Task.WhenAll(statsTask, dateTask);
                
                return new WorktreeInfo(
                    entry.Path,
                    entry.Head ?? string.Empty,
                    entry.Branch,
                    statsTask.Result.ChangedFiles,
                    statsTask.Result.Additions,
                    statsTask.Result.Deletions,
                    entry.IsCurrent,
                    dateTask.Result);
            }
            finally
            {
                semaphore.Release();
            }
        }).ToArray();

        var worktrees = await Task.WhenAll(worktreeTasks);
        return worktrees.ToList();
    }

    public async Task<IReadOnlyList<CommitInfo>> GetCommitsAsync(
        string repoPath,
        int limit = 50,
        CancellationToken cancellationToken = default,
        int skip = 0)
    {
        var args = new List<string>
        {
            "log",
            "--decorate",
            "--shortstat",
            "--format=%H|%h|%s|%an|%ci|%P|%D",
            "--all",
            "-n",
            limit.ToString(CultureInfo.InvariantCulture)
        };
        
        if (skip > 0)
        {
            args.Add("--skip");
            args.Add(skip.ToString(CultureInfo.InvariantCulture));
        }
        
        var result = await RunGitAsync(repoPath, cancellationToken, args.ToArray());

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load commits: {Error}", result.StandardError);
            return Array.Empty<CommitInfo>();
        }

        var commits = new List<CommitInfo>();
        CommitInfoBuilder? current = null;
        foreach (var line in SplitLines(result.StandardOutput))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var parts = line.Split('|');
            if (parts.Length >= 7)
            {
                if (current is not null)
                {
                    commits.Add(current.Build());
                }

                if (!DateTimeOffset.TryParse(parts[4], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date))
                {
                    date = DateTimeOffset.Now;
                }

                var parentTokens = parts[5]
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(token => !string.IsNullOrWhiteSpace(token))
                    .ToArray();
                var isMerge = parentTokens.Length > 1;
                var refs = parts[6]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .ToArray();

                current = new CommitInfoBuilder(
                    parts[0],
                    parts[1],
                    parts[2],
                    parts[3],
                    date,
                    parentTokens,
                    refs,
                    isMerge);
                continue;
            }

            if (current is not null)
            {
                ParseShortStatDetailed(line, out var filesChanged, out var additions, out var deletions);
                if (filesChanged.HasValue || additions.HasValue || deletions.HasValue)
                {
                    current = current with
                    {
                        FilesChanged = filesChanged,
                        Additions = additions,
                        Deletions = deletions
                    };
                }
            }
        }

        if (current is not null)
        {
            commits.Add(current.Build());
        }

        return commits;
    }

    public async Task<string> GetCommitDiffAsync(string repoPath, string commitHash, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(
            repoPath,
            cancellationToken,
            "show",
            "--stat",
            "--patch",
            commitHash);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load commit diff: {Error}", result.StandardError);
            return string.Empty;
        }

        return result.StandardOutput;
    }

    public async Task<CommitDiff?> GetCommitDiffStructuredAsync(string repoPath, string commitHash, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(
            repoPath,
            cancellationToken,
            "show",
            "--no-color",
            "--patch",
            "--unified=3",
            commitHash);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load commit diff: {Error}", result.StandardError);
            return null;
        }

        return ParseCommitDiff(commitHash, result.StandardOutput);
    }

    public async Task<IReadOnlyList<StashInfo>> GetStashesAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "stash", "list", "--format=%gd|%gs|%ci");
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load stashes: {Error}", result.StandardError);
            return Array.Empty<StashInfo>();
        }

        var stashes = new List<StashInfo>();
        foreach (var line in SplitLines(result.StandardOutput))
        {
            var parts = line.Split('|');
            if (parts.Length < 3)
            {
                continue;
            }

            if (!DateTimeOffset.TryParse(parts[2], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date))
            {
                date = DateTimeOffset.Now;
            }

            var reference = parts[0];
            var rawMessage = parts[1];
            var branch = ExtractStashBranch(rawMessage);
            var message = CleanStashMessage(rawMessage);

            stashes.Add(new StashInfo(reference, message, date, branch));
        }

        if (stashes.Count == 0)
        {
            return stashes;
        }

        var redundantTasks = stashes.Select(async stash =>
        {
            var redundant = await IsStashRedundantAsync(repoPath, stash, cancellationToken);
            return stash with { IsRedundant = redundant };
        });

        return (await Task.WhenAll(redundantTasks)).ToList();
    }

    private static int? TryParseStashIndex(string reference)
    {
        var match = Regex.Match(reference, @"stash@\{(\d+)\}");
        if (!match.Success)
        {
            return null;
        }

        return int.TryParse(match.Groups[1].Value, out var index) ? index : null;
    }

    private async Task<bool> IsStashRedundantAsync(string repoPath, StashInfo stash, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(stash.Branch))
        {
            return false;
        }

        var index = TryParseStashIndex(stash.Reference);
        if (!index.HasValue)
        {
            return false;
        }

        var stashRef = $"stash@{{{index.Value}}}";
        var filesResult = await RunGitAsync(repoPath, cancellationToken, "stash", "show", "--name-only", stashRef);
        if (filesResult.ExitCode != 0)
        {
            return false;
        }

        var files = SplitLines(filesResult.StandardOutput).ToList();
        if (files.Count == 0)
        {
            return true;
        }

        foreach (var file in files)
        {
            var stashContentResult = await RunGitAsync(repoPath, cancellationToken, "show", $"{stashRef}:{file}");
            if (stashContentResult.ExitCode != 0)
            {
                return false;
            }

            var branchContentResult = await RunGitAsync(repoPath, cancellationToken, "show", $"{stash.Branch}:{file}");
            if (branchContentResult.ExitCode != 0)
            {
                branchContentResult = await RunGitAsync(repoPath, cancellationToken, "show", $"origin/{stash.Branch}:{file}");
                if (branchContentResult.ExitCode != 0)
                {
                    return false;
                }
            }

            if (!string.Equals(stashContentResult.StandardOutput, branchContentResult.StandardOutput, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static string ExtractStashBranch(string message)
    {
        var match = Regex.Match(message, @"(?:WIP )?[Oo]n ([^:]+):");
        return match.Success ? match.Groups[1].Value.Trim() : string.Empty;
    }

    private static string CleanStashMessage(string message)
    {
        return Regex.Replace(message, @"^(?:WIP )?[Oo]n [^:]+: ", string.Empty).Trim();
    }

    public async Task<string?> GetRepoSlugAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "config", "--get", "remote.origin.url");
        if (result.ExitCode != 0 || string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            _logger.LogWarning("Failed to resolve repo slug: {Error}", result.StandardError);
            return null;
        }

        var url = result.StandardOutput.Trim();
        if (url.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            url = url.Substring(0, url.Length - 4);
        }

        if (url.StartsWith("git@", StringComparison.OrdinalIgnoreCase))
        {
            var parts = url.Split(':', 2);
            if (parts.Length != 2)
            {
                return null;
            }

            var host = parts[0].Substring("git@".Length);
            if (!string.Equals(host, "github.com", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return parts[1];
        }

        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            if (!string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return uri.AbsolutePath.Trim('/');
        }

        return null;
    }

    public async Task<string> GetBranchDiffAsync(
        string repoPath,
        string baseBranch,
        string targetBranch,
        bool useThreeDot,
        CancellationToken cancellationToken = default)
    {
        var range = useThreeDot
            ? $"{baseBranch}...{targetBranch}"
            : $"{baseBranch}..{targetBranch}";

        var result = await RunGitAsync(
            repoPath,
            cancellationToken,
            "diff",
            "--stat",
            "--patch",
            range);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load branch diff: {Error}", result.StandardError);
            return string.Empty;
        }

        return result.StandardOutput;
    }

    public async Task<(string Diff, IReadOnlyList<string> ConflictFiles)> GetBranchMergePreviewAsync(
        string repoPath,
        string baseBranch,
        string targetBranch,
        CancellationToken cancellationToken = default)
    {
        var conflictFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            var mergeTreeResult = await RunGitAsync(
                repoPath,
                cancellationToken,
                "merge-tree",
                "--write-tree",
                baseBranch,
                targetBranch);

            if (mergeTreeResult.ExitCode != 0)
            {
                throw new InvalidOperationException("merge-tree failed");
            }

            var lines = mergeTreeResult.StandardOutput
                .Trim()
                .Split('\n', StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length == 0)
            {
                return (string.Empty, Array.Empty<string>());
            }

            foreach (var line in lines)
            {
                if (!line.StartsWith("CONFLICT", StringComparison.Ordinal))
                {
                    continue;
                }

                var fileMatch = Regex.Match(line, @"(?:in|for) (.+?)(?:\s*$|\s+\()");
                if (fileMatch.Success)
                {
                    conflictFiles.Add(fileMatch.Groups[1].Value.Trim());
                }
            }

            var treeSha = lines[0].Trim();
            var diffResult = await RunGitAsync(
                repoPath,
                cancellationToken,
                "diff",
                baseBranch,
                treeSha,
                "--patch",
                "--stat");

            if (diffResult.ExitCode != 0)
            {
                diffResult = await RunGitAsync(
                    repoPath,
                    cancellationToken,
                    "diff",
                    $"{baseBranch}...{targetBranch}",
                    "--patch",
                    "--stat");
            }

            return (diffResult.StandardOutput, conflictFiles.ToList());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "merge-tree failed, falling back to three-dot diff.");
            var fallback = await RunGitAsync(
                repoPath,
                cancellationToken,
                "diff",
                $"{baseBranch}...{targetBranch}",
                "--patch",
                "--stat");

            return (fallback.StandardOutput, Array.Empty<string>());
        }
    }

    public async Task<string?> ResolveBaseBranchAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var candidates = new[]
        {
            "origin/master",
            "origin/main",
            "master",
            "main"
        };

        foreach (var candidate in candidates)
        {
            var result = await RunGitAsync(repoPath, cancellationToken, "rev-parse", "--verify", candidate);
            if (result.ExitCode == 0)
            {
                return candidate;
            }
        }

        return null;
    }

    public CommitDiff? ParseDiffToCommitDiff(string diffId, string rawDiff)
    {
        if (string.IsNullOrWhiteSpace(rawDiff))
        {
            return null;
        }

        return ParseCommitDiff(diffId, rawDiff);
    }

    public async Task<IReadOnlyList<StashFile>> GetStashFilesAsync(string repoPath, string stashRef, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "stash", "show", stashRef, "--numstat");
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load stash files: {Error}", result.StandardError);
            return Array.Empty<StashFile>();
        }

        var files = new List<StashFile>();
        foreach (var line in SplitLines(result.StandardOutput))
        {
            var parts = line.Split('\t');
            if (parts.Length < 3)
            {
                continue;
            }

            var additions = ParseStat(parts[0]);
            var deletions = ParseStat(parts[1]);
            var path = parts[2];
            files.Add(new StashFile(path, additions, deletions, string.Empty));
        }

        return files;
    }

    public async Task<string> GetStashFileDiffAsync(string repoPath, string stashRef, string filePath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "diff", $"{stashRef}^", stashRef, "--", filePath);
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load stash diff: {Error}", result.StandardError);
            return string.Empty;
        }

        return result.StandardOutput;
    }

    public async Task<WorkingStatus> GetWorkingStatusAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "status", "--porcelain");
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load working status: {Error}", result.StandardError);
            return new WorkingStatus(Array.Empty<WorkingFile>(), Array.Empty<WorkingFile>());
        }

        var staged = new List<WorkingFile>();
        var unstaged = new List<WorkingFile>();

        foreach (var line in SplitLines(result.StandardOutput))
        {
            if (string.IsNullOrWhiteSpace(line) || line.Length < 3)
            {
                continue;
            }

            var stagedStatus = line[0];
            var unstagedStatus = line[1];
            var path = line.Substring(3).Trim();
            if (path.Contains(" -> ", StringComparison.Ordinal))
            {
                path = path.Split(" -> ").Last();
            }

            var isUntracked = stagedStatus == '?' && unstagedStatus == '?';

            if (stagedStatus != ' ' && stagedStatus != '?')
            {
                staged.Add(new WorkingFile(path, stagedStatus.ToString(), true, isUntracked));
            }

            if (unstagedStatus != ' ')
            {
                unstaged.Add(new WorkingFile(path, unstagedStatus.ToString(), false, isUntracked));
            }
        }

        return new WorkingStatus(staged, unstaged);
    }

    public async Task<string> GetFileDiffAsync(
        string repoPath,
        string filePath,
        bool staged,
        CancellationToken cancellationToken = default)
    {
        var args = staged
            ? new[] { "diff", "--staged", "--", filePath }
            : new[] { "diff", "--", filePath };

        var result = await RunGitAsync(repoPath, cancellationToken, args);
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load diff: {Error}", result.StandardError);
            return string.Empty;
        }

        return result.StandardOutput;
    }

    public async Task<StagingFileDiff?> GetStagingFileDiffAsync(
        string repoPath,
        WorkingFile file,
        CancellationToken cancellationToken = default)
    {
        return await GetStagingFileDiffAsync(repoPath, file.Path, file.IsStaged, file.IsUntracked, cancellationToken);
    }

    public async Task<StagingFileDiff?> GetStagingFileDiffAsync(
        string repoPath,
        string filePath,
        bool staged,
        bool isUntracked,
        CancellationToken cancellationToken = default)
    {
        var args = staged
            ? new[] { "diff", "--staged", "--", filePath }
            : new[] { "diff", "--", filePath };

        var result = await RunGitAsync(repoPath, cancellationToken, args);
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load staging diff: {Error}", result.StandardError);
            return null;
        }

        if (string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            if (!staged && isUntracked)
            {
                return await BuildUntrackedDiffAsync(repoPath, filePath, cancellationToken);
            }

            return null;
        }

        return ParseStagingDiff(filePath, result.StandardOutput);
    }

    public async Task<string?> GetWorkingFileContentAsync(
        string repoPath,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoPath) || string.IsNullOrWhiteSpace(filePath))
        {
            return null;
        }

        var root = Path.GetFullPath(repoPath);
        if (!root.EndsWith(Path.DirectorySeparatorChar))
        {
            root += Path.DirectorySeparatorChar;
        }

        var fullPath = Path.GetFullPath(Path.Combine(root, filePath));
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!File.Exists(fullPath))
        {
            return null;
        }

        return await File.ReadAllTextAsync(fullPath, cancellationToken);
    }

    public async Task<int> GetBehindCountAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var upstream = await GetUpstreamBranchAsync(repoPath, cancellationToken);
        if (string.IsNullOrWhiteSpace(upstream))
        {
            return 0;
        }

        var result = await RunGitAsync(repoPath, cancellationToken, "rev-list", "--left-right", "--count", $"{upstream}...HEAD");
        if (result.ExitCode != 0)
        {
            return 0;
        }

        var parts = result.StandardOutput.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 1 && int.TryParse(parts[0], out var behind))
        {
            return behind;
        }

        return 0;
    }

    private async Task<string?> GetUpstreamBranchAsync(string repoPath, CancellationToken cancellationToken)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "rev-parse", "--abbrev-ref", "--symbolic-full-name", "@{u}");
        if (result.ExitCode != 0)
        {
            return null;
        }

        var upstream = result.StandardOutput.Trim();
        return string.IsNullOrWhiteSpace(upstream) ? null : upstream;
    }

    private async Task<HashSet<string>> GetMergedBranchesAsync(string repoPath, CancellationToken cancellationToken)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "branch", "--merged");
        if (result.ExitCode != 0)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var names = SplitLines(result.StandardOutput)
            .Select(line => line.TrimStart('*', ' '))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToArray();

        return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }

    private async Task<HashSet<string>> GetUnmergedBranchesAsync(string repoPath, CancellationToken cancellationToken)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "branch", "--no-merged");
        if (result.ExitCode != 0)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var names = SplitLines(result.StandardOutput)
            .Select(line => line.TrimStart('*', ' '))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToArray();

        return new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
    }

    private sealed record BranchMeta(DateTimeOffset? LastCommitDate, DateTimeOffset? FirstCommitDate, int CommitCount);

    private sealed record BranchMetaCacheEntry(string CommitHash, BranchMeta Meta);

    private string BuildBranchCacheKey(string repoPath, string branchName)
    {
        return $"{repoPath}::{branchName}";
    }

    private bool TryGetCachedBranchMeta(string repoPath, string branchName, string commitHash, out BranchMeta meta)
    {
        var key = BuildBranchCacheKey(repoPath, branchName);
        if (_branchMetaCache.TryGetValue(key, out var entry) &&
            string.Equals(entry.CommitHash, commitHash, StringComparison.OrdinalIgnoreCase))
        {
            meta = entry.Meta;
            return true;
        }

        meta = new BranchMeta(null, null, 0);
        return false;
    }

    private async Task<BranchMeta> FetchBranchMetaAsync(
        string repoPath,
        string branchName,
        string commitHash,
        SemaphoreSlim semaphore,
        CancellationToken cancellationToken)
    {
        await semaphore.WaitAsync(cancellationToken);
        try
        {
            var meta = await GetBranchMetaAsync(repoPath, branchName, cancellationToken);
            var key = BuildBranchCacheKey(repoPath, branchName);
            _branchMetaCache[key] = new BranchMetaCacheEntry(commitHash, meta);
            return meta;
        }
        finally
        {
            semaphore.Release();
        }
    }

    private async Task<BranchMeta> GetBranchMetaAsync(string repoPath, string branchName, CancellationToken cancellationToken)
    {
        var lastTask = RunGitAsync(repoPath, cancellationToken, "log", "-1", "--format=%ci", branchName);
        var firstTask = RunGitAsync(repoPath, cancellationToken, "log", branchName, "--reverse", "--format=%ci", "-1");
        var countTask = RunGitAsync(repoPath, cancellationToken, "rev-list", "--count", branchName);

        await Task.WhenAll(lastTask, firstTask, countTask);

        static DateTimeOffset? ParseDate(ProcessResult result)
        {
            if (result.ExitCode != 0)
            {
                return null;
            }

            var raw = result.StandardOutput.Trim();
            return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date)
                ? date
                : null;
        }

        static int ParseCount(ProcessResult result)
        {
            if (result.ExitCode != 0)
            {
                return 0;
            }

            return int.TryParse(result.StandardOutput.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var count)
                ? count
                : 0;
        }

        return new BranchMeta(
            ParseDate(lastTask.Result),
            ParseDate(firstTask.Result),
            ParseCount(countTask.Result));
    }

    private async Task<DateTimeOffset?> GetLastCommitDateForPathAsync(string worktreePath, CancellationToken cancellationToken)
    {
        var result = await _processRunner.RunAsync(
            "git",
            new[] { "-C", worktreePath, "log", "-1", "--format=%ci" },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            return null;
        }

        var raw = result.StandardOutput.Trim();
        if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date))
        {
            return date;
        }

        return null;
    }

    private async Task<ProcessResult> RunGitAsync(
        string repoPath,
        CancellationToken cancellationToken,
        params string[] args)
    {
        var fullArgs = new List<string> { "-C", repoPath };
        fullArgs.AddRange(args);

        return await _processRunner.RunAsync(
            "git",
            fullArgs,
            cancellationToken: cancellationToken);
    }

    private async Task<ProcessResult> RunGitAsync(
        string repoPath,
        CancellationToken cancellationToken,
        IEnumerable<string> args)
    {
        var fullArgs = new List<string> { "-C", repoPath };
        fullArgs.AddRange(args);

        return await _processRunner.RunAsync(
            "git",
            fullArgs,
            cancellationToken: cancellationToken);
    }

    private async Task<WorktreeStats> GetWorktreeStatsAsync(string worktreePath, CancellationToken cancellationToken)
    {
        var status = await _processRunner.RunAsync(
            "git",
            new[] { "-C", worktreePath, "status", "--porcelain" },
            cancellationToken: cancellationToken);

        var changedFiles = status.ExitCode == 0
            ? SplitLines(status.StandardOutput).Count(line => !string.IsNullOrWhiteSpace(line))
            : 0;

        var diff = await _processRunner.RunAsync(
            "git",
            new[] { "-C", worktreePath, "diff", "--shortstat" },
            cancellationToken: cancellationToken);

        var additions = 0;
        var deletions = 0;
        if (diff.ExitCode == 0)
        {
            var diffLine = diff.StandardOutput.Trim();
            ParseShortStat(diffLine, out additions, out deletions);
        }

        return new WorktreeStats(changedFiles, additions, deletions);
    }

    private static void ParseShortStat(string input, out int additions, out int deletions)
    {
        additions = 0;
        deletions = 0;
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        var tokens = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var token in tokens)
        {
            if (token.Contains("insertion"))
            {
                if (int.TryParse(token.Split(' ')[0], out var value))
                {
                    additions = value;
                }
            }
            else if (token.Contains("deletion"))
            {
                if (int.TryParse(token.Split(' ')[0], out var value))
                {
                    deletions = value;
                }
            }
        }
    }

    private static void ParseShortStatDetailed(string input, out int? filesChanged, out int? additions, out int? deletions)
    {
        filesChanged = null;
        additions = null;
        deletions = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        var tokens = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var token in tokens)
        {
            if (token.Contains("file"))
            {
                if (int.TryParse(token.Split(' ')[0], out var value))
                {
                    filesChanged = value;
                }
            }
            else if (token.Contains("insertion"))
            {
                if (int.TryParse(token.Split(' ')[0], out var value))
                {
                    additions = value;
                }
            }
            else if (token.Contains("deletion"))
            {
                if (int.TryParse(token.Split(' ')[0], out var value))
                {
                    deletions = value;
                }
            }
        }
    }

    private sealed record CommitInfoBuilder(
        string Hash,
        string ShortHash,
        string Subject,
        string Author,
        DateTimeOffset Date,
        IReadOnlyList<string> Parents,
        IReadOnlyList<string> Refs,
        bool IsMerge)
    {
        public int? FilesChanged { get; init; }
        public int? Additions { get; init; }
        public int? Deletions { get; init; }

        public CommitInfo Build()
        {
            return new CommitInfo(
                Hash,
                ShortHash,
                Subject,
                Author,
                Date,
                Parents,
                Refs,
                IsMerge,
                FilesChanged,
                Additions,
                Deletions);
        }
    }

    private static IReadOnlyList<string> SplitLines(string input)
    {
        return input
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Where(line => line is not null)
            .ToArray();
    }

    private static CommitDiff? ParseCommitDiff(string commitHash, string raw)
    {
        var lines = SplitLines(raw);
        string message = string.Empty;
        string author = string.Empty;
        DateTimeOffset date = DateTimeOffset.MinValue;
        var files = new List<CommitDiffFile>();

        CommitDiffFileBuilder? currentFile = null;
        CommitDiffHunkBuilder? currentHunk = null;

        foreach (var line in lines)
        {
            if (line.StartsWith("commit ", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("Author:", StringComparison.Ordinal))
            {
                author = line.Substring("Author:".Length).Trim();
                continue;
            }

            if (line.StartsWith("Date:", StringComparison.Ordinal))
            {
                var rawDate = line.Substring("Date:".Length).Trim();
                if (!DateTimeOffset.TryParse(rawDate, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out date))
                {
                    date = DateTimeOffset.Now;
                }
                continue;
            }

            if (line.StartsWith("diff --git ", StringComparison.Ordinal))
            {
                if (currentHunk is not null && currentFile is not null)
                {
                    currentFile.Hunks.Add(currentHunk.Build());
                }

                if (currentFile is not null)
                {
                    files.Add(currentFile.Build());
                }

                currentHunk = null;
                currentFile = CommitDiffFileBuilder.FromDiffHeader(line);
                continue;
            }

            if (currentFile is null)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (line.StartsWith("    ", StringComparison.Ordinal) && string.IsNullOrWhiteSpace(message))
                {
                    message = line.Trim();
                }
                continue;
            }

            if (line.StartsWith("--- ", StringComparison.Ordinal))
            {
                var path = line.Substring(4).Trim();
                currentFile.OldPath = NormalizeDiffPath(path);
                continue;
            }

            if (line.StartsWith("+++ ", StringComparison.Ordinal))
            {
                var path = line.Substring(4).Trim();
                currentFile.Path = NormalizeDiffPath(path);
                continue;
            }

            if (line.StartsWith("new file", StringComparison.Ordinal))
            {
                currentFile.Status = CommitDiffFileStatus.Added;
                continue;
            }

            if (line.StartsWith("deleted file", StringComparison.Ordinal))
            {
                currentFile.Status = CommitDiffFileStatus.Deleted;
                continue;
            }

            if (line.StartsWith("rename from ", StringComparison.Ordinal))
            {
                currentFile.Status = CommitDiffFileStatus.Renamed;
                currentFile.OldPath = line.Substring("rename from ".Length).Trim();
                continue;
            }

            if (line.StartsWith("rename to ", StringComparison.Ordinal))
            {
                currentFile.Path = line.Substring("rename to ".Length).Trim();
                continue;
            }

            if (line.StartsWith("Binary files ", StringComparison.Ordinal))
            {
                currentFile.IsBinary = true;
                continue;
            }

            if (line.StartsWith("@@", StringComparison.Ordinal))
            {
                if (currentHunk is not null)
                {
                    currentFile.Hunks.Add(currentHunk.Build());
                }

                currentHunk = CommitDiffHunkBuilder.FromHeader(line);
                continue;
            }

            if (currentHunk is not null)
            {
                currentHunk.AddLine(line, currentFile);
            }
        }

        if (currentHunk is not null && currentFile is not null)
        {
            currentFile.Hunks.Add(currentHunk.Build());
        }

        if (currentFile is not null)
        {
            files.Add(currentFile.Build());
        }

        var totalAdditions = files.Sum(file => file.Additions);
        var totalDeletions = files.Sum(file => file.Deletions);

        return new CommitDiff(
            commitHash,
            message,
            author,
            date == DateTimeOffset.MinValue ? DateTimeOffset.Now : date,
            totalAdditions,
            totalDeletions,
            files,
            raw);
    }

    private static readonly Regex HunkRegex =
        new(@"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static StagingFileDiff ParseStagingDiff(string filePath, string diffOutput)
    {
        var lines = SplitLines(diffOutput);
        var hunks = new List<StagingDiffHunk>();
        var currentLines = new List<StagingDiffLine>();
        var currentRawLines = new List<string>();
        string? currentHeader = null;
        int oldLineNum = 0;
        int newLineNum = 0;
        int lineIndex = 0;
        int currentOldStart = 0;
        int currentOldLines = 0;
        int currentNewStart = 0;
        int currentNewLines = 0;
        int additions = 0;
        int deletions = 0;
        bool isBinary = false;
        var status = StagingFileDiffStatus.Modified;
        string? oldPath = null;

        var fileHeader = new StringBuilder();
        foreach (var line in lines)
        {
            if (line.StartsWith("diff --git", StringComparison.Ordinal) ||
                line.StartsWith("---", StringComparison.Ordinal) ||
                line.StartsWith("+++", StringComparison.Ordinal))
            {
                fileHeader.AppendLine(line);
            }

            if (line.StartsWith("+++", StringComparison.Ordinal))
            {
                break;
            }
        }

        foreach (var line in lines)
        {
            if (line.StartsWith("Binary files", StringComparison.Ordinal))
            {
                isBinary = true;
                continue;
            }

            if (line.StartsWith("new file mode", StringComparison.Ordinal))
            {
                status = StagingFileDiffStatus.Added;
                continue;
            }

            if (line.StartsWith("deleted file mode", StringComparison.Ordinal))
            {
                status = StagingFileDiffStatus.Deleted;
                continue;
            }

            if (line.StartsWith("rename from ", StringComparison.Ordinal))
            {
                oldPath = line.Substring("rename from ".Length).Trim();
                status = StagingFileDiffStatus.Renamed;
                continue;
            }

            var match = HunkRegex.Match(line);
            if (match.Success)
            {
                if (currentHeader is not null)
                {
                    var rawPatch = fileHeader + string.Join("\n", currentRawLines) + "\n";
                    var hunk = new StagingDiffHunk(
                        currentHeader,
                        currentOldStart,
                        currentOldLines,
                        currentNewStart,
                        currentNewLines,
                        rawPatch,
                        currentLines.ToList());
                    hunks.Add(hunk);
                }

                currentOldStart = ParseHunkValue(match.Groups[1].Value);
                currentOldLines = ParseHunkValue(match.Groups[2].Success ? match.Groups[2].Value : "1");
                currentNewStart = ParseHunkValue(match.Groups[3].Value);
                currentNewLines = ParseHunkValue(match.Groups[4].Success ? match.Groups[4].Value : "1");

                oldLineNum = currentOldStart;
                newLineNum = currentNewStart;
                lineIndex = 0;
                currentLines = new List<StagingDiffLine>();
                currentRawLines = new List<string> { line };
                currentHeader = line;
                continue;
            }

            if (currentHeader is null)
            {
                continue;
            }

            if (line.StartsWith("+", StringComparison.Ordinal) && !line.StartsWith("+++", StringComparison.Ordinal))
            {
                currentRawLines.Add(line);
                additions++;
                currentLines.Add(new StagingDiffLine(
                    StagingDiffLineType.Add,
                    line.Substring(1),
                    lineIndex++,
                    null,
                    newLineNum++));
            }
            else if (line.StartsWith("-", StringComparison.Ordinal) && !line.StartsWith("---", StringComparison.Ordinal))
            {
                currentRawLines.Add(line);
                deletions++;
                currentLines.Add(new StagingDiffLine(
                    StagingDiffLineType.Delete,
                    line.Substring(1),
                    lineIndex++,
                    oldLineNum++,
                    null));
            }
            else if (line.StartsWith(" ", StringComparison.Ordinal))
            {
                currentRawLines.Add(line);
                currentLines.Add(new StagingDiffLine(
                    StagingDiffLineType.Context,
                    line.Substring(1),
                    lineIndex++,
                    oldLineNum++,
                    newLineNum++));
            }
        }

        if (currentHeader is not null)
        {
            var rawPatch = fileHeader + string.Join("\n", currentRawLines) + "\n";
            var hunk = new StagingDiffHunk(
                currentHeader,
                currentOldStart,
                currentOldLines,
                currentNewStart,
                currentNewLines,
                rawPatch,
                currentLines.ToList());
            hunks.Add(hunk);
        }

        return new StagingFileDiff(
            filePath,
            oldPath,
            status,
            isBinary,
            additions,
            deletions,
            hunks);
    }

    private static int ParseHunkValue(string value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 0;
    }

    private async Task<StagingFileDiff?> BuildUntrackedDiffAsync(string repoPath, string filePath, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(Path.Combine(repoPath, filePath));
        var fullRepoPath = Path.GetFullPath(repoPath);

        if (!fullPath.StartsWith(fullRepoPath + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!File.Exists(fullPath))
        {
            return null;
        }

        var content = await File.ReadAllTextAsync(fullPath, cancellationToken);
        var fileLines = SplitLines(content);
        var header = $"@@ -0,0 +1,{fileLines.Count} @@";
        var patchLines = fileLines.Select(line => "+" + line);
        var rawPatch =
            $"diff --git a/{filePath} b/{filePath}\n" +
            "new file mode 100644\n" +
            "--- /dev/null\n" +
            $"+++ b/{filePath}\n" +
            header +
            "\n" +
            string.Join("\n", patchLines) +
            "\n";

        var lines = fileLines
            .Select((line, index) => new StagingDiffLine(
                StagingDiffLineType.Add,
                line,
                index,
                null,
                index + 1))
            .ToList();

        var hunk = new StagingDiffHunk(
            header,
            0,
            0,
            1,
            fileLines.Count,
            rawPatch,
            lines);

        return new StagingFileDiff(
            filePath,
            null,
            StagingFileDiffStatus.Untracked,
            false,
            fileLines.Count,
            0,
            new[] { hunk });
    }

    private static string NormalizeDiffPath(string path)
    {
        if (path.StartsWith("a/", StringComparison.Ordinal) || path.StartsWith("b/", StringComparison.Ordinal))
        {
            return path.Substring(2);
        }

        return path;
    }

    private sealed class CommitDiffFileBuilder
    {
        public string Path { get; set; } = string.Empty;
        public string? OldPath { get; set; }
        public CommitDiffFileStatus Status { get; set; } = CommitDiffFileStatus.Modified;
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public bool IsBinary { get; set; }
        public List<CommitDiffHunk> Hunks { get; } = new();

        public CommitDiffFile Build()
        {
            return new CommitDiffFile(Path, OldPath, Status, Additions, Deletions, IsBinary, Hunks);
        }

        public static CommitDiffFileBuilder FromDiffHeader(string line)
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var builder = new CommitDiffFileBuilder();
            if (parts.Length >= 4)
            {
                builder.OldPath = NormalizeDiffPath(parts[2]);
                builder.Path = NormalizeDiffPath(parts[3]);
            }

            return builder;
        }
    }

    private sealed class CommitDiffHunkBuilder
    {
        public int OldStart { get; init; }
        public int OldLines { get; init; }
        public int NewStart { get; init; }
        public int NewLines { get; init; }
        public string Header { get; init; } = string.Empty;
        public List<CommitDiffLine> Lines { get; } = new();

        private int _currentOld;
        private int _currentNew;

        public static CommitDiffHunkBuilder FromHeader(string header)
        {
            var trimmed = header.Trim();
            var parts = trimmed.Split(' ');
            var oldInfo = parts.Length > 1 ? parts[1] : "-0,0";
            var newInfo = parts.Length > 2 ? parts[2] : "+0,0";

            ParseHunkRange(oldInfo, out var oldStart, out var oldLines);
            ParseHunkRange(newInfo, out var newStart, out var newLines);

            var builder = new CommitDiffHunkBuilder
            {
                OldStart = oldStart,
                OldLines = oldLines,
                NewStart = newStart,
                NewLines = newLines,
                Header = header
            };

            builder._currentOld = oldStart;
            builder._currentNew = newStart;
            return builder;
        }

        public void AddLine(string raw, CommitDiffFileBuilder file)
        {
            if (raw.Length == 0)
            {
                Lines.Add(new CommitDiffLine(CommitDiffLineType.Context, _currentOld++, _currentNew++, string.Empty));
                return;
            }

            var prefix = raw[0];
            var content = raw.Length > 1 ? raw.Substring(1) : string.Empty;
            switch (prefix)
            {
                case '+':
                    Lines.Add(new CommitDiffLine(CommitDiffLineType.Add, null, _currentNew++, content));
                    file.Additions++;
                    break;
                case '-':
                    Lines.Add(new CommitDiffLine(CommitDiffLineType.Delete, _currentOld++, null, content));
                    file.Deletions++;
                    break;
                default:
                    Lines.Add(new CommitDiffLine(CommitDiffLineType.Context, _currentOld++, _currentNew++, raw.Length > 0 ? raw.Substring(1) : raw));
                    break;
            }
        }

        public CommitDiffHunk Build()
        {
            return new CommitDiffHunk(OldStart, OldLines, NewStart, NewLines, Header, Lines);
        }

        private static void ParseHunkRange(string token, out int start, out int length)
        {
            start = 0;
            length = 0;
            var cleaned = token.TrimStart('-', '+');
            var parts = cleaned.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length >= 1)
            {
                int.TryParse(parts[0], out start);
            }
            if (parts.Length >= 2)
            {
                int.TryParse(parts[1], out length);
            }
            else
            {
                length = 1;
            }
        }
    }

    private static int ParseStat(string input)
    {
        return int.TryParse(input, out var value) ? value : 0;
    }

    private static IReadOnlyList<WorktreeEntry> ParseWorktreeEntries(string input, string repoPath)
    {
        var entries = new List<WorktreeEntry>();
        WorktreeEntryBuilder? current = null;

        foreach (var line in SplitLines(input))
        {
            if (line.StartsWith("worktree ", StringComparison.Ordinal))
            {
                if (current is not null)
                {
                    entries.Add(current.Build());
                }

                current = new WorktreeEntryBuilder { Path = line.Substring("worktree ".Length).Trim(), RepoPath = repoPath };
                continue;
            }

            if (current is null)
            {
                continue;
            }

            if (line.StartsWith("HEAD ", StringComparison.Ordinal))
            {
                current.Head = line.Substring("HEAD ".Length).Trim();
            }
            else if (line.StartsWith("branch ", StringComparison.Ordinal))
            {
                current.Branch = line.Substring("branch ".Length).Trim();
            }
            else if (line.StartsWith("bare", StringComparison.Ordinal))
            {
                current.IsBare = true;
            }
        }

        if (current is not null)
        {
            entries.Add(current.Build());
        }

        return entries;
    }

    private sealed record WorktreeStats(int ChangedFiles, int Additions, int Deletions);

    private sealed class WorktreeEntryBuilder
    {
        public string Path { get; init; } = string.Empty;
        public string? Head { get; set; }
        public string? Branch { get; set; }
        public bool IsBare { get; set; }
        public string RepoPath { get; init; } = string.Empty;

        public WorktreeEntry Build()
        {
            var isCurrent = string.Equals(Path, RepoPath, StringComparison.OrdinalIgnoreCase);
            return new WorktreeEntry(Path, Head, Branch, IsBare, isCurrent);
        }
    }

    private sealed record WorktreeEntry(string Path, string? Head, string? Branch, bool IsBare, bool IsCurrent);
}
