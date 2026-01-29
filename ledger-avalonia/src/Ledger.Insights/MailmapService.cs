using System.Text.RegularExpressions;
using Ledger.Core;
using Ledger.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Ledger.Insights;

public sealed class MailmapService
{
    private static readonly Regex MailmapLineRegex = new(
        @"^(.+?)\s*<([^>]+)>\s+(?:(.+?)\s+)?<([^>]+)>$",
        RegexOptions.Compiled);

    private static readonly Regex ShortlogLineRegex = new(
        @"^\s*(\d+)\s+(.+?)\s+<([^>]+)>$",
        RegexOptions.Compiled);

    private readonly ProcessRunner _processRunner;
    private readonly ILogger<MailmapService> _logger;

    public MailmapService(ProcessRunner processRunner, ILogger<MailmapService> logger)
    {
        _processRunner = processRunner;
        _logger = logger;
    }

    public async Task<IReadOnlyList<MailmapEntry>> GetMailmapAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoPath))
        {
            return Array.Empty<MailmapEntry>();
        }

        var mailmapPath = Path.Combine(repoPath, ".mailmap");
        if (!File.Exists(mailmapPath))
        {
            return Array.Empty<MailmapEntry>();
        }

        try
        {
            var content = await File.ReadAllTextAsync(mailmapPath, cancellationToken);
            var entries = new List<MailmapEntry>();
            foreach (var line in SplitLines(content))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#'))
                {
                    continue;
                }

                var match = MailmapLineRegex.Match(trimmed);
                if (!match.Success)
                {
                    continue;
                }

                entries.Add(new MailmapEntry(
                    match.Groups[1].Value.Trim(),
                    match.Groups[2].Value.Trim(),
                    string.IsNullOrWhiteSpace(match.Groups[3].Value) ? null : match.Groups[3].Value.Trim(),
                    match.Groups[4].Value.Trim()));
            }

            return entries;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to read .mailmap.");
            return Array.Empty<MailmapEntry>();
        }
    }

    public async Task<IReadOnlyList<AuthorIdentity>> GetAuthorIdentitiesAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoPath))
        {
            return Array.Empty<AuthorIdentity>();
        }

        var result = await _processRunner.RunAsync(
            "git",
            new[] { "-C", repoPath, "shortlog", "-sne", "--all" },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load author identities: {Error}", result.StandardError);
            return Array.Empty<AuthorIdentity>();
        }

        var identities = new List<AuthorIdentity>();
        foreach (var line in SplitLines(result.StandardOutput))
        {
            var match = ShortlogLineRegex.Match(line);
            if (!match.Success)
            {
                continue;
            }

            if (!int.TryParse(match.Groups[1].Value, out var commitCount))
            {
                commitCount = 0;
            }

            identities.Add(new AuthorIdentity(
                match.Groups[2].Value.Trim(),
                match.Groups[3].Value.Trim(),
                commitCount));
        }

        return identities
            .OrderByDescending(identity => identity.CommitCount)
            .ToList();
    }

    public IReadOnlyList<MailmapSuggestion> BuildSuggestions(IReadOnlyList<AuthorIdentity> identities)
    {
        var suggestions = new List<MailmapSuggestion>();
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        string Normalize(string value) =>
            value
                .ToLowerInvariant()
                .Replace(".", string.Empty, StringComparison.Ordinal)
                .Replace("_", string.Empty, StringComparison.Ordinal)
                .Replace("-", string.Empty, StringComparison.Ordinal)
                .Replace(" ", string.Empty, StringComparison.Ordinal);

        for (var i = 0; i < identities.Count; i++)
        {
            var primary = identities[i];
            if (used.Contains(primary.Email))
            {
                continue;
            }

            var aliases = new List<AuthorIdentity>();
            var confidence = "low";

            for (var j = i + 1; j < identities.Count; j++)
            {
                var candidate = identities[j];
                if (used.Contains(candidate.Email))
                {
                    continue;
                }

                var nameMatch = Normalize(primary.Name) == Normalize(candidate.Name);
                var primaryPrefix = Normalize(primary.Email.Split('@')[0]);
                var candidatePrefix = Normalize(candidate.Email.Split('@')[0]);
                var emailPrefixMatch = primaryPrefix == candidatePrefix && primaryPrefix.Length >= 3;
                var primaryName = Normalize(primary.Name);
                var candidateName = Normalize(candidate.Name);
                var partialNameMatch = primaryName.Contains(candidateName, StringComparison.Ordinal) ||
                                       candidateName.Contains(primaryName, StringComparison.Ordinal);

                if (nameMatch)
                {
                    aliases.Add(candidate);
                    used.Add(candidate.Email);
                    confidence = "high";
                }
                else if (emailPrefixMatch)
                {
                    aliases.Add(candidate);
                    used.Add(candidate.Email);
                    if (confidence == "low")
                    {
                        confidence = "medium";
                    }
                }
                else if (partialNameMatch && candidateName.Length >= 3)
                {
                    aliases.Add(candidate);
                    used.Add(candidate.Email);
                    if (confidence == "low")
                    {
                        confidence = "medium";
                    }
                }
            }

            if (aliases.Count > 0)
            {
                suggestions.Add(new MailmapSuggestion(
                    primary.Name,
                    primary.Email,
                    aliases,
                    confidence));
            }

            used.Add(primary.Email);
        }

        var confidenceOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["high"] = 0,
            ["medium"] = 1,
            ["low"] = 2
        };

        return suggestions
            .OrderBy(s => confidenceOrder.TryGetValue(s.Confidence, out var order) ? order : 3)
            .ThenByDescending(s => s.Aliases.Sum(a => a.CommitCount))
            .ToList();
    }

    public async Task<IReadOnlyList<MailmapSuggestion>> SuggestMailmapEntriesAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var identities = await GetAuthorIdentitiesAsync(repoPath, cancellationToken);
        return BuildSuggestions(identities);
    }

    public async Task<MailmapResult> AddMailmapEntriesAsync(string repoPath, IReadOnlyList<MailmapEntry> entries, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoPath))
        {
            return new MailmapResult(false, "No repository selected.");
        }

        if (entries.Count == 0)
        {
            return new MailmapResult(false, "No entries to add.");
        }

        var mailmapPath = Path.Combine(repoPath, ".mailmap");
        try
        {
            var content = string.Empty;
            if (File.Exists(mailmapPath))
            {
                content = await File.ReadAllTextAsync(mailmapPath, cancellationToken);
                if (!content.EndsWith('\n'))
                {
                    content += "\n";
                }
            }
            else
            {
                content = "# .mailmap - Author identity mapping\n# Format: Canonical Name <canonical@email> Alias Name <alias@email>\n\n";
            }

            foreach (var entry in entries)
            {
                var line = string.IsNullOrWhiteSpace(entry.AliasName)
                    ? $"{entry.CanonicalName} <{entry.CanonicalEmail}> <{entry.AliasEmail}>"
                    : $"{entry.CanonicalName} <{entry.CanonicalEmail}> {entry.AliasName} <{entry.AliasEmail}>";
                content += line + "\n";
            }

            await File.WriteAllTextAsync(mailmapPath, content, cancellationToken);
            return new MailmapResult(true, $"Added {entries.Count} entries to .mailmap.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update .mailmap.");
            return new MailmapResult(false, "Failed to update .mailmap.");
        }
    }

    public async Task<MailmapResult> RemoveMailmapEntryAsync(string repoPath, MailmapEntry entry, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoPath))
        {
            return new MailmapResult(false, "No repository selected.");
        }

        var mailmapPath = Path.Combine(repoPath, ".mailmap");
        if (!File.Exists(mailmapPath))
        {
            return new MailmapResult(false, "No .mailmap file found.");
        }

        try
        {
            var content = await File.ReadAllTextAsync(mailmapPath, cancellationToken);
            var lines = SplitLines(content);
            var targetLine = string.IsNullOrWhiteSpace(entry.AliasName)
                ? $"{entry.CanonicalName} <{entry.CanonicalEmail}> <{entry.AliasEmail}>"
                : $"{entry.CanonicalName} <{entry.CanonicalEmail}> {entry.AliasName} <{entry.AliasEmail}>";

            var filtered = lines.Where(line => !string.Equals(line.Trim(), targetLine.Trim(), StringComparison.Ordinal)).ToList();
            if (filtered.Count == lines.Count)
            {
                return new MailmapResult(false, "Entry not found in .mailmap.");
            }

            await File.WriteAllTextAsync(mailmapPath, string.Join("\n", filtered), cancellationToken);
            return new MailmapResult(true, "Removed entry from .mailmap.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to update .mailmap.");
            return new MailmapResult(false, "Failed to update .mailmap.");
        }
    }

    private static IReadOnlyList<string> SplitLines(string input)
    {
        return input
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Where(line => line is not null)
            .ToArray();
    }
}
