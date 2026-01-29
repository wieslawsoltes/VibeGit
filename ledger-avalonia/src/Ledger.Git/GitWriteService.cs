using Ledger.Core;
using Ledger.Infrastructure;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Ledger.Git;

public sealed class GitWriteService
{
    private readonly ProcessRunner _processRunner;
    private readonly GitReadService _gitReadService;
    private readonly ILogger<GitWriteService> _logger;

    public GitWriteService(ProcessRunner processRunner, GitReadService gitReadService, ILogger<GitWriteService> logger)
    {
        _processRunner = processRunner;
        _gitReadService = gitReadService;
        _logger = logger;
    }

    public async Task<OperationResult> CheckoutBranchAsync(string repoPath, string branchName, CancellationToken cancellationToken = default)
    {
        var stashResult = await AutoStashIfDirtyAsync(repoPath, cancellationToken);
        if (!stashResult.Success)
        {
            return stashResult;
        }

        var result = await RunGitAsync(repoPath, cancellationToken, "checkout", "--ignore-other-worktrees", branchName);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok($"Checked out {branchName}.");
    }

    public async Task<OperationResult> CheckoutRemoteBranchAsync(string repoPath, string remoteBranch, CancellationToken cancellationToken = default)
    {
        var stashResult = await AutoStashIfDirtyAsync(repoPath, cancellationToken);
        if (!stashResult.Success)
        {
            return stashResult;
        }

        var localName = remoteBranch;
        if (remoteBranch.StartsWith("remotes/", StringComparison.OrdinalIgnoreCase))
        {
            localName = remoteBranch.Substring("remotes/".Length);
            if (localName.Contains('/'))
            {
                localName = localName.Split('/').Last();
            }
        }

        var result = await RunGitAsync(repoPath, cancellationToken, "checkout", "--ignore-other-worktrees", "-b", localName, "--track", remoteBranch);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok($"Checked out remote {remoteBranch}.");
    }

    public async Task<OperationResult> CheckoutWorktreeBranchAsync(string repoPath, WorktreeInfo worktree, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(worktree.Branch))
        {
            return OperationResult.Fail("Worktree has no branch checked out.");
        }

        var branchName = NormalizeBranchName(worktree.Branch);
        return await CheckoutBranchAsync(repoPath, branchName, cancellationToken);
    }

    public async Task<OperationResult> ApplyWorktreeChangesAsync(string repoPath, WorktreeInfo worktree, CancellationToken cancellationToken = default)
    {
        var diff = await _processRunner.RunAsync(
            "git",
            new[] { "-C", worktree.Path, "diff", "HEAD" },
            cancellationToken: cancellationToken);

        if (diff.ExitCode != 0)
        {
            return OperationResult.Fail("Failed to capture worktree diff.");
        }

        if (!string.IsNullOrWhiteSpace(diff.StandardOutput))
        {
            var tempFile = Path.GetTempFileName();
            try
            {
                await File.WriteAllTextAsync(tempFile, diff.StandardOutput, cancellationToken);
                var apply = await _processRunner.RunAsync(
                    "git",
                    new[] { "-C", repoPath, "apply", "--3way", tempFile },
                    cancellationToken: cancellationToken);

                if (apply.ExitCode != 0)
                {
                    return OperationResult.Fail("Failed to apply patch to current branch.");
                }
            }
            finally
            {
                try
                {
                    File.Delete(tempFile);
                }
                catch
                {
                    // ignore
                }
            }
        }

        await CopyUntrackedAsync(repoPath, worktree.Path, cancellationToken);
        return OperationResult.Ok("Applied worktree changes to current branch.");
    }

    public async Task<OperationResult> RescueWorktreeAsync(string repoPath, WorktreeInfo worktree, CancellationToken cancellationToken = default)
    {
        var originalBranch = await GetCurrentBranchAsync(repoPath, cancellationToken);
        var baseBranch = await GetDefaultBranchAsync(repoPath, cancellationToken);
        var newBranch = GenerateBranchNameFromWorktree(worktree.Path);

        var stashResult = await AutoStashIfDirtyAsync(repoPath, cancellationToken);
        if (!stashResult.Success)
        {
            return stashResult;
        }

        var create = await RunGitAsync(repoPath, cancellationToken, "checkout", "-b", newBranch, baseBranch);
        if (create.ExitCode != 0)
        {
            return OperationResult.Fail(create.StandardError.Trim());
        }

        var applyResult = await ApplyWorktreeChangesAsync(repoPath, worktree, cancellationToken);
        if (!applyResult.Success)
        {
            return applyResult;
        }

        var add = await RunGitAsync(repoPath, cancellationToken, "add", "-A");
        if (add.ExitCode != 0)
        {
            return OperationResult.Fail(add.StandardError.Trim());
        }

        if (!string.IsNullOrWhiteSpace(originalBranch))
        {
            await RunGitAsync(repoPath, cancellationToken, "checkout", originalBranch);
        }

        return OperationResult.Ok($"Rescued worktree into {newBranch}.");
    }

    public async Task<OperationResult> StageFileAsync(string repoPath, string filePath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "add", filePath);
        return result.ExitCode == 0 ? OperationResult.Ok("Staged file.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> UnstageFileAsync(string repoPath, string filePath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "restore", "--staged", filePath);
        return result.ExitCode == 0 ? OperationResult.Ok("Unstaged file.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> StageAllAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "add", "-A");
        return result.ExitCode == 0 ? OperationResult.Ok("Staged all changes.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> UnstageAllAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "restore", "--staged", ".");
        return result.ExitCode == 0 ? OperationResult.Ok("Unstaged all changes.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> DiscardFileAsync(string repoPath, WorkingFile file, CancellationToken cancellationToken = default)
    {
        if (file.IsUntracked)
        {
            var clean = await RunGitAsync(repoPath, cancellationToken, "clean", "-fd", "--", file.Path);
            return clean.ExitCode == 0 ? OperationResult.Ok("Removed untracked file.") : OperationResult.Fail(clean.StandardError.Trim());
        }

        var result = await RunGitAsync(repoPath, cancellationToken, "restore", "--", file.Path);
        return result.ExitCode == 0 ? OperationResult.Ok("Discarded changes.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> SaveWorkingFileContentAsync(
        string repoPath,
        string filePath,
        string content,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoPath) || string.IsNullOrWhiteSpace(filePath))
        {
            return OperationResult.Fail("Invalid file path.");
        }

        var root = Path.GetFullPath(repoPath);
        if (!root.EndsWith(Path.DirectorySeparatorChar))
        {
            root += Path.DirectorySeparatorChar;
        }

        var fullPath = Path.GetFullPath(Path.Combine(root, filePath));
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            return OperationResult.Fail("Invalid file path.");
        }

        try
        {
            await File.WriteAllTextAsync(fullPath, content, cancellationToken);
            return OperationResult.Ok("Saved file.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save file content.");
            return OperationResult.Fail("Failed to save file.");
        }
    }

    public async Task<OperationResult> StageHunkAsync(string repoPath, WorkingFile file, int hunkIndex, CancellationToken cancellationToken = default)
    {
        var diff = await _gitReadService.GetStagingFileDiffAsync(repoPath, file.Path, staged: false, file.IsUntracked, cancellationToken);
        if (diff is null)
        {
            return OperationResult.Fail("Could not load file diff.");
        }

        if (hunkIndex < 0 || hunkIndex >= diff.Hunks.Count)
        {
            return OperationResult.Fail($"Invalid hunk index: {hunkIndex}");
        }

        var hunk = diff.Hunks[hunkIndex];
        if (string.IsNullOrWhiteSpace(hunk.RawPatch))
        {
            return OperationResult.Fail("Hunk has no patch data.");
        }

        return await ApplyPatchAsync(repoPath, hunk.RawPatch, cancellationToken, "--cached");
    }

    public async Task<OperationResult> UnstageHunkAsync(string repoPath, WorkingFile file, int hunkIndex, CancellationToken cancellationToken = default)
    {
        var diff = await _gitReadService.GetStagingFileDiffAsync(repoPath, file.Path, staged: true, file.IsUntracked, cancellationToken);
        if (diff is null)
        {
            return OperationResult.Fail("Could not load staged diff.");
        }

        if (hunkIndex < 0 || hunkIndex >= diff.Hunks.Count)
        {
            return OperationResult.Fail($"Invalid hunk index: {hunkIndex}");
        }

        var hunk = diff.Hunks[hunkIndex];
        if (string.IsNullOrWhiteSpace(hunk.RawPatch))
        {
            return OperationResult.Fail("Hunk has no patch data.");
        }

        return await ApplyPatchAsync(repoPath, hunk.RawPatch, cancellationToken, "--cached", "-R");
    }

    public async Task<OperationResult> DiscardHunkAsync(string repoPath, WorkingFile file, int hunkIndex, CancellationToken cancellationToken = default)
    {
        var diff = await _gitReadService.GetStagingFileDiffAsync(repoPath, file.Path, staged: false, file.IsUntracked, cancellationToken);
        if (diff is null)
        {
            return OperationResult.Fail("Could not load file diff.");
        }

        if (hunkIndex < 0 || hunkIndex >= diff.Hunks.Count)
        {
            return OperationResult.Fail($"Invalid hunk index: {hunkIndex}");
        }

        var hunk = diff.Hunks[hunkIndex];
        if (string.IsNullOrWhiteSpace(hunk.RawPatch))
        {
            return OperationResult.Fail("Hunk has no patch data.");
        }

        return await ApplyPatchAsync(repoPath, hunk.RawPatch, cancellationToken, "-R");
    }

    public async Task<OperationResult> StageLinesAsync(string repoPath, WorkingFile file, int hunkIndex, IReadOnlyList<int> lineIndices, CancellationToken cancellationToken = default)
    {
        if (lineIndices.Count == 0)
        {
            return OperationResult.Fail("No lines selected.");
        }

        var diff = await _gitReadService.GetStagingFileDiffAsync(repoPath, file.Path, staged: false, file.IsUntracked, cancellationToken);
        if (diff is null)
        {
            return OperationResult.Fail("Could not load file diff.");
        }

        if (hunkIndex < 0 || hunkIndex >= diff.Hunks.Count)
        {
            return OperationResult.Fail($"Invalid hunk index: {hunkIndex}");
        }

        var patch = BuildPartialPatch(file.Path, diff.Hunks[hunkIndex], lineIndices, revert: false);
        return await ApplyPatchAsync(repoPath, patch, cancellationToken, "--cached");
    }

    public async Task<OperationResult> UnstageLinesAsync(string repoPath, WorkingFile file, int hunkIndex, IReadOnlyList<int> lineIndices, CancellationToken cancellationToken = default)
    {
        if (lineIndices.Count == 0)
        {
            return OperationResult.Fail("No lines selected.");
        }

        var diff = await _gitReadService.GetStagingFileDiffAsync(repoPath, file.Path, staged: true, file.IsUntracked, cancellationToken);
        if (diff is null)
        {
            return OperationResult.Fail("Could not load staged diff.");
        }

        if (hunkIndex < 0 || hunkIndex >= diff.Hunks.Count)
        {
            return OperationResult.Fail($"Invalid hunk index: {hunkIndex}");
        }

        var patch = BuildPartialPatch(file.Path, diff.Hunks[hunkIndex], lineIndices, revert: true);
        return await ApplyPatchAsync(repoPath, patch, cancellationToken, "--cached");
    }

    public async Task<OperationResult> DiscardLinesAsync(string repoPath, WorkingFile file, int hunkIndex, IReadOnlyList<int> lineIndices, CancellationToken cancellationToken = default)
    {
        if (lineIndices.Count == 0)
        {
            return OperationResult.Fail("No lines selected.");
        }

        var diff = await _gitReadService.GetStagingFileDiffAsync(repoPath, file.Path, staged: false, file.IsUntracked, cancellationToken);
        if (diff is null)
        {
            return OperationResult.Fail("Could not load file diff.");
        }

        if (hunkIndex < 0 || hunkIndex >= diff.Hunks.Count)
        {
            return OperationResult.Fail($"Invalid hunk index: {hunkIndex}");
        }

        var patch = BuildPartialPatch(file.Path, diff.Hunks[hunkIndex], lineIndices, revert: true);
        return await ApplyPatchAsync(repoPath, patch, cancellationToken);
    }

    public async Task<OperationResult> CommitAsync(
        string repoPath,
        string summary,
        string? description,
        bool allowBehind,
        CancellationToken cancellationToken = default)
    {
        if (!allowBehind)
        {
            var behind = await GetBehindCountAsync(repoPath, cancellationToken);
            if (behind > 0)
            {
                return OperationResult.Fail($"Behind origin by {behind}. Use Pull & Commit.");
            }
        }

        var args = new List<string> { "commit", "-m", summary };
        if (!string.IsNullOrWhiteSpace(description))
        {
            args.Add("-m");
            args.Add(description);
        }

        var result = await RunGitAsync(repoPath, cancellationToken, args.ToArray());
        return result.ExitCode == 0 ? OperationResult.Ok("Commit created.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> PullAndCommitAsync(
        string repoPath,
        string summary,
        string? description,
        CancellationToken cancellationToken = default)
    {
        var stashResult = await AutoStashIfDirtyAsync(repoPath, cancellationToken);
        if (!stashResult.Success)
        {
            return stashResult;
        }

        var pull = await RunGitAsync(repoPath, cancellationToken, "pull", "origin", "HEAD", "--rebase");
        if (pull.ExitCode != 0)
        {
            return OperationResult.Fail("Pull with rebase failed.");
        }

        return await CommitAsync(repoPath, summary, description, true, cancellationToken);
    }

    public async Task<OperationResult> ApplyStashAsync(string repoPath, string stashRef, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "stash", "apply", stashRef);
        return result.ExitCode == 0 ? OperationResult.Ok("Stash applied.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> PopStashAsync(string repoPath, string stashRef, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "stash", "pop", stashRef);
        return result.ExitCode == 0 ? OperationResult.Ok("Stash popped.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> DropStashAsync(string repoPath, string stashRef, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "stash", "drop", stashRef);
        return result.ExitCode == 0 ? OperationResult.Ok("Stash dropped.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> StashToBranchAsync(string repoPath, string stashRef, string branchName, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "stash", "branch", branchName, stashRef);
        return result.ExitCode == 0 ? OperationResult.Ok("Stash converted to branch.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> ApplyStashToBranchAsync(string repoPath, string stashRef, string branchName, CancellationToken cancellationToken = default)
    {
        var gitDirResult = await RunGitAsync(repoPath, cancellationToken, "rev-parse", "--git-dir");
        if (gitDirResult.ExitCode != 0)
        {
            return OperationResult.Fail("Failed to locate git directory.");
        }

        var gitDir = gitDirResult.StandardOutput.Trim();
        var gitDirPath = Path.IsPathRooted(gitDir) ? gitDir : Path.Combine(repoPath, gitDir);
        var tempRoot = Path.Combine(gitDirPath, "ledger-temp-worktrees");
        Directory.CreateDirectory(tempRoot);

        var tempPath = Path.Combine(tempRoot, $"stash-{DateTime.UtcNow:yyyyMMddHHmmss}");
        var addResult = await RunGitAsync(repoPath, cancellationToken, "worktree", "add", tempPath, branchName);
        if (addResult.ExitCode != 0)
        {
            return OperationResult.Fail(addResult.StandardError.Trim());
        }

        try
        {
            var apply = await _processRunner.RunAsync(
                "git",
                new[] { "-C", tempPath, "stash", "apply", stashRef },
                cancellationToken: cancellationToken);
            if (apply.ExitCode != 0)
            {
                return OperationResult.Fail("Failed to apply stash in worktree.");
            }

            var add = await _processRunner.RunAsync(
                "git",
                new[] { "-C", tempPath, "add", "-A" },
                cancellationToken: cancellationToken);
            if (add.ExitCode != 0)
            {
                return OperationResult.Fail("Failed to stage stash changes.");
            }

            var commit = await _processRunner.RunAsync(
                "git",
                new[] { "-C", tempPath, "commit", "-m", $"Apply stash {stashRef}" },
                cancellationToken: cancellationToken);
            if (commit.ExitCode != 0)
            {
                return OperationResult.Fail("Failed to commit stash changes.");
            }
        }
        finally
        {
            await RunGitAsync(repoPath, cancellationToken, "worktree", "remove", "--force", tempPath);
        }

        return OperationResult.Ok("Applied stash to branch.");
    }

    public async Task<OperationResult> CheckoutCommitAsync(string repoPath, string commitHash, CancellationToken cancellationToken = default)
    {
        var stashResult = await AutoStashIfDirtyAsync(repoPath, cancellationToken);
        if (!stashResult.Success)
        {
            return stashResult;
        }

        var result = await RunGitAsync(repoPath, cancellationToken, "checkout", commitHash);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok($"Checked out {commitHash}.");
    }

    public async Task<OperationResult> ResetToCommitAsync(string repoPath, string commitHash, ResetMode mode, CancellationToken cancellationToken = default)
    {
        var modeArg = mode switch
        {
            ResetMode.Soft => "--soft",
            ResetMode.Hard => "--hard",
            _ => "--mixed"
        };

        var result = await RunGitAsync(repoPath, cancellationToken, "reset", modeArg, commitHash);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok($"Reset {mode} to {commitHash}.");
    }

    public async Task<OperationResult> OpenRepoInTerminalAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                var result = await _processRunner.RunAsync(
                    "open",
                    new[] { "-a", "Terminal", repoPath },
                    cancellationToken: cancellationToken);

                return result.ExitCode == 0
                    ? OperationResult.Ok("Opened terminal.")
                    : OperationResult.Fail(result.StandardError.Trim());
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var result = await _processRunner.RunAsync(
                    "cmd.exe",
                    new[] { "/c", "start", "cmd", "/k", $"cd /d \"{repoPath}\"" },
                    cancellationToken: cancellationToken);

                return result.ExitCode == 0
                    ? OperationResult.Ok("Opened terminal.")
                    : OperationResult.Fail(result.StandardError.Trim());
            }

            var linuxResult = await _processRunner.RunAsync(
                "x-terminal-emulator",
                new[] { "--working-directory", repoPath },
                cancellationToken: cancellationToken);

            return linuxResult.ExitCode == 0
                ? OperationResult.Ok("Opened terminal.")
                : OperationResult.Fail(linuxResult.StandardError.Trim());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open terminal");
            return OperationResult.Fail("Failed to open terminal.");
        }
    }

    public async Task<OperationResult> CreateBranchAsync(string repoPath, string branchName, bool checkout, CancellationToken cancellationToken = default)
    {
        if (checkout)
        {
            var result = await RunGitAsync(repoPath, cancellationToken, "checkout", "-b", branchName);
            if (result.ExitCode != 0)
            {
                return OperationResult.Fail(result.StandardError.Trim());
            }
            return OperationResult.Ok($"Created and checked out {branchName}.");
        }
        else
        {
            var result = await RunGitAsync(repoPath, cancellationToken, "branch", branchName);
            if (result.ExitCode != 0)
            {
                return OperationResult.Fail(result.StandardError.Trim());
            }
            return OperationResult.Ok($"Created branch {branchName}.");
        }
    }

    public async Task<OperationResult> DeleteBranchAsync(string repoPath, string branchName, bool isRemote, CancellationToken cancellationToken = default)
    {
        if (isRemote)
        {
            // Extract the remote name and branch from the full remote branch reference
            var remoteBranch = branchName;
            if (remoteBranch.StartsWith("remotes/", StringComparison.OrdinalIgnoreCase))
            {
                remoteBranch = remoteBranch.Substring("remotes/".Length);
            }

            var parts = remoteBranch.Split('/', 2);
            if (parts.Length < 2)
            {
                return OperationResult.Fail("Invalid remote branch format");
            }

            var remote = parts[0];
            var branch = parts[1];

            var result = await RunGitAsync(repoPath, cancellationToken, "push", remote, "--delete", branch);
            if (result.ExitCode != 0)
            {
                return OperationResult.Fail(result.StandardError.Trim());
            }
            return OperationResult.Ok($"Deleted remote branch {branchName}.");
        }
        else
        {
            var result = await RunGitAsync(repoPath, cancellationToken, "branch", "-D", branchName);
            if (result.ExitCode != 0)
            {
                return OperationResult.Fail(result.StandardError.Trim());
            }
            return OperationResult.Ok($"Deleted branch {branchName}.");
        }
    }

    public async Task<OperationResult> RenameBranchAsync(string repoPath, string oldName, string newName, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "branch", "-m", oldName, newName);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }
        return OperationResult.Ok($"Renamed branch {oldName} to {newName}.");
    }

    public async Task<OperationResult> PushBranchAsync(string repoPath, string branchName, bool setUpstream, CancellationToken cancellationToken = default)
    {
        var args = setUpstream
            ? new[] { "push", "-u", "origin", branchName }
            : new[] { "push", "origin", branchName };

        var result = await RunGitAsync(repoPath, cancellationToken, args);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }
        return OperationResult.Ok($"Pushed {branchName} to origin.");
    }

    public async Task<OperationResult> DeleteWorktreeAsync(string repoPath, WorktreeInfo worktree, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "worktree", "remove", "--force", worktree.Path);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }
        return OperationResult.Ok($"Deleted worktree at {worktree.Path}.");
    }

    public async Task<OperationResult> CreateWorktreeAsync(
        string repoPath,
        string worktreePath,
        string branchName,
        bool createBranch,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoPath) ||
            string.IsNullOrWhiteSpace(worktreePath) ||
            string.IsNullOrWhiteSpace(branchName))
        {
            return OperationResult.Fail("Missing worktree details.");
        }

        var resolvedPath = Path.IsPathRooted(worktreePath)
            ? worktreePath
            : Path.Combine(repoPath, worktreePath);

        resolvedPath = Path.GetFullPath(resolvedPath);
        if (Directory.Exists(resolvedPath) || File.Exists(resolvedPath))
        {
            return OperationResult.Fail("Worktree path already exists.");
        }

        var args = new List<string> { "worktree", "add" };
        if (createBranch)
        {
            args.Add("-b");
            args.Add(branchName);
        }

        args.Add(resolvedPath);

        if (!createBranch)
        {
            args.Add(branchName);
        }

        var result = await RunGitAsync(repoPath, cancellationToken, args.ToArray());
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok($"Created worktree at {resolvedPath}.");
    }

    public enum ResetMode
    {
        Mixed,
        Soft,
        Hard
    }

    private async Task<int> GetBehindCountAsync(string repoPath, CancellationToken cancellationToken)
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

    private async Task<OperationResult> AutoStashIfDirtyAsync(string repoPath, CancellationToken cancellationToken)
    {
        var status = await RunGitAsync(repoPath, cancellationToken, "status", "--porcelain");
        if (status.ExitCode != 0)
        {
            return OperationResult.Fail("Failed to read repository status.");
        }

        if (string.IsNullOrWhiteSpace(status.StandardOutput))
        {
            return OperationResult.Ok("Working tree clean.");
        }

        var stash = await RunGitAsync(repoPath, cancellationToken, "stash", "push", "--include-untracked", "-m", "Ledger auto-stash");
        if (stash.ExitCode != 0)
        {
            return OperationResult.Fail("Failed to stash changes.");
        }

        return OperationResult.Ok("Auto-stashed changes.");
    }

    private async Task<string> GetCurrentBranchAsync(string repoPath, CancellationToken cancellationToken)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "rev-parse", "--abbrev-ref", "HEAD");
        return result.ExitCode == 0 ? result.StandardOutput.Trim() : string.Empty;
    }

    private async Task<string> GetDefaultBranchAsync(string repoPath, CancellationToken cancellationToken)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "symbolic-ref", "refs/remotes/origin/HEAD");
        if (result.ExitCode == 0)
        {
            var raw = result.StandardOutput.Trim();
            if (raw.Contains('/'))
            {
                return raw.Split('/').Last();
            }
        }

        var mainExists = await RunGitAsync(repoPath, cancellationToken, "show-ref", "--verify", "refs/heads/main");
        if (mainExists.ExitCode == 0)
        {
            return "main";
        }

        return "master";
    }

    private static string NormalizeBranchName(string branch)
    {
        if (branch.StartsWith("refs/heads/", StringComparison.OrdinalIgnoreCase))
        {
            return branch.Substring("refs/heads/".Length);
        }

        return branch;
    }

    private static string GenerateBranchNameFromWorktree(string path)
    {
        var folder = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrWhiteSpace(folder))
        {
            folder = "worktree";
        }

        var sanitized = string.Concat(folder.Select(ch => char.IsLetterOrDigit(ch) || ch == '-' ? ch : '-'));
        var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        return $"rescue/{sanitized}-{stamp}";
    }

    private async Task CopyUntrackedAsync(string repoPath, string worktreePath, CancellationToken cancellationToken)
    {
        var list = await _processRunner.RunAsync(
            "git",
            new[] { "-C", worktreePath, "ls-files", "--others", "--exclude-standard" },
            cancellationToken: cancellationToken);

        if (list.ExitCode != 0)
        {
            return;
        }

        foreach (var file in list.StandardOutput.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
        {
            var source = Path.Combine(worktreePath, file);
            var destination = Path.Combine(repoPath, file);
            var destinationDir = Path.GetDirectoryName(destination);
            if (!string.IsNullOrWhiteSpace(destinationDir))
            {
                Directory.CreateDirectory(destinationDir);
            }

            if (File.Exists(source))
            {
                File.Copy(source, destination, true);
            }
        }
    }

    private async Task<ProcessResult> RunGitAsync(string repoPath, CancellationToken cancellationToken, params string[] args)
    {
        var fullArgs = new List<string> { "-C", repoPath };
        fullArgs.AddRange(args);

        var result = await _processRunner.RunAsync("git", fullArgs, cancellationToken: cancellationToken);
        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Git command failed: git {Args} -> {Error}", string.Join(' ', fullArgs), result.StandardError);
        }

        return result;
    }

    private async Task<OperationResult> ApplyPatchAsync(string repoPath, string patch, CancellationToken cancellationToken, params string[] args)
    {
        if (string.IsNullOrWhiteSpace(patch))
        {
            return OperationResult.Fail("Patch is empty.");
        }

        var tempFile = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(tempFile, patch, cancellationToken);
            var applyArgs = new List<string> { "apply" };
            applyArgs.AddRange(args);
            applyArgs.Add(tempFile);
            var result = await RunGitAsync(repoPath, cancellationToken, applyArgs.ToArray());
            return result.ExitCode == 0
                ? OperationResult.Ok("Applied patch.")
                : OperationResult.Fail(result.StandardError.Trim());
        }
        finally
        {
            try
            {
                File.Delete(tempFile);
            }
            catch
            {
                // ignore
            }
        }
    }

    private static string BuildPartialPatch(string filePath, StagingDiffHunk hunk, IReadOnlyList<int> selectedLineIndices, bool revert)
    {
        var selected = new HashSet<int>(selectedLineIndices);
        var patchLines = new List<string>();
        int oldCount = 0;
        int newCount = 0;

        foreach (var line in hunk.Lines)
        {
            var isSelected = selected.Contains(line.LineIndex);

            switch (line.Type)
            {
                case StagingDiffLineType.Context:
                    patchLines.Add(" " + line.Content);
                    oldCount++;
                    newCount++;
                    break;
                case StagingDiffLineType.Add:
                    if (revert)
                    {
                        if (isSelected)
                        {
                            patchLines.Add("-" + line.Content);
                            oldCount++;
                        }
                        else
                        {
                            patchLines.Add(" " + line.Content);
                            oldCount++;
                            newCount++;
                        }
                    }
                    else if (isSelected)
                    {
                        patchLines.Add("+" + line.Content);
                        newCount++;
                    }
                    break;
                case StagingDiffLineType.Delete:
                    if (revert)
                    {
                        if (isSelected)
                        {
                            patchLines.Add("+" + line.Content);
                            newCount++;
                        }
                    }
                    else
                    {
                        if (isSelected)
                        {
                            patchLines.Add("-" + line.Content);
                            oldCount++;
                        }
                        else
                        {
                            patchLines.Add(" " + line.Content);
                            oldCount++;
                            newCount++;
                        }
                    }
                    break;
            }
        }

        var oldStart = revert ? hunk.NewStart : hunk.OldStart;
        var header = $"@@ -{oldStart},{oldCount} +{hunk.NewStart},{newCount} @@";
        return $"diff --git a/{filePath} b/{filePath}\n" +
               $"--- a/{filePath}\n" +
               $"+++ b/{filePath}\n" +
               header +
               "\n" +
               string.Join("\n", patchLines) +
               "\n";
    }

    // ============ New Methods for 100% Feature Parity ============

    public async Task<OperationResult> CreateStashAsync(string repoPath, string? message, bool includeUntracked, CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "stash", "push" };
        
        if (!string.IsNullOrWhiteSpace(message))
        {
            args.Add("-m");
            args.Add(message);
        }
        else
        {
            var timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            args.Add("-m");
            args.Add($"Ledger stash {timestamp}");
        }

        if (includeUntracked)
        {
            args.Add("--include-untracked");
        }

        var result = await RunGitAsync(repoPath, cancellationToken, args.ToArray());
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok("Changes stashed.");
    }

    public async Task<OperationResult> FetchAsync(string repoPath, string? remote, string? branch, CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "fetch" };

        if (!string.IsNullOrWhiteSpace(remote))
        {
            args.Add(remote);
            if (!string.IsNullOrWhiteSpace(branch))
            {
                args.Add(branch);
            }
        }
        else
        {
            args.Add("--all");
        }

        var result = await RunGitAsync(repoPath, cancellationToken, args.ToArray());
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok("Fetch completed.");
    }

    public async Task<OperationResult> PullAsync(string repoPath, bool rebase, CancellationToken cancellationToken = default)
    {
        var stashResult = await AutoStashIfDirtyAsync(repoPath, cancellationToken);
        if (!stashResult.Success)
        {
            return stashResult;
        }

        var args = rebase
            ? new[] { "pull", "--rebase" }
            : new[] { "pull" };

        var result = await RunGitAsync(repoPath, cancellationToken, args);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok(rebase ? "Pulled with rebase." : "Pulled.");
    }

    public async Task<OperationResult> MergeBranchAsync(string repoPath, string branchName, CancellationToken cancellationToken = default)
    {
        var result = await RunGitAsync(repoPath, cancellationToken, "merge", branchName);
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok($"Merged {branchName}.");
    }

    public async Task<OperationResult> AmendCommitAsync(string repoPath, string? newMessage, CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "commit", "--amend" };

        if (!string.IsNullOrWhiteSpace(newMessage))
        {
            args.Add("-m");
            args.Add(newMessage);
        }
        else
        {
            args.Add("--no-edit");
        }

        var result = await RunGitAsync(repoPath, cancellationToken, args.ToArray());
        if (result.ExitCode != 0)
        {
            return OperationResult.Fail(result.StandardError.Trim());
        }

        return OperationResult.Ok("Commit amended.");
    }
}
