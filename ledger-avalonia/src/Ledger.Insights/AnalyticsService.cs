using System.Globalization;
using Ledger.Core;
using Ledger.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Ledger.Insights;

public sealed class AnalyticsService
{
    private readonly ProcessRunner _processRunner;
    private readonly ILogger<AnalyticsService> _logger;

    public AnalyticsService(ProcessRunner processRunner, ILogger<AnalyticsService> logger)
    {
        _processRunner = processRunner;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ContributorStat>> GetContributorStatsAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            "git",
            new[] { "-C", repoPath, "log", "--use-mailmap", "--format=%aN|%aE|%ci", "--all" },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load contributor stats: {Error}", result.StandardError);
            return Array.Empty<ContributorStat>();
        }

        var stats = new List<ContributorStat>();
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

            stats.Add(new ContributorStat(parts[0], parts[1], date));
        }

        return stats;
    }

    public async Task<IReadOnlyList<MergeCommitInfo>> GetTechTreeAsync(string repoPath, int limit = 50, CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            "git",
            new[] { "-C", repoPath, "log", "--first-parent", "--merges", "--format=%H|%s|%an|%ci", "-n", limit.ToString(CultureInfo.InvariantCulture) },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load merge commits: {Error}", result.StandardError);
            return Array.Empty<MergeCommitInfo>();
        }

        var merges = new List<MergeCommitInfo>();
        foreach (var line in SplitLines(result.StandardOutput))
        {
            var parts = line.Split('|');
            if (parts.Length < 4)
            {
                continue;
            }

            var hash = parts[0];
            var subject = parts[1];
            var author = parts[2];
            var date = DateTimeOffset.TryParse(parts[3], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)
                ? parsed
                : DateTimeOffset.Now;

            var (additions, deletions) = await GetDiffStatsAsync(repoPath, hash, cancellationToken);
            merges.Add(new MergeCommitInfo(hash, subject, author, date, additions, deletions));
        }

        return merges;
    }

    private async Task<(int Additions, int Deletions)> GetDiffStatsAsync(string repoPath, string hash, CancellationToken cancellationToken)
    {
        var result = await _processRunner.RunAsync(
            "git",
            new[] { "-C", repoPath, "show", "--stat", "--format=", hash },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            return (0, 0);
        }

        var statLine = SplitLines(result.StandardOutput).LastOrDefault() ?? string.Empty;
        var additions = 0;
        var deletions = 0;
        var tokens = statLine.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var token in tokens)
        {
            if (token.Contains("insertion") && int.TryParse(token.Split(' ')[0], out var add))
            {
                additions = add;
            }
            else if (token.Contains("deletion") && int.TryParse(token.Split(' ')[0], out var del))
            {
                deletions = del;
            }
        }

        return (additions, deletions);
    }

    private static IReadOnlyList<string> SplitLines(string input)
    {
        return input
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Where(line => line is not null)
            .ToArray();
    }
}
