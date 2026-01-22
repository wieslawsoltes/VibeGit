namespace Ledger.Core;

public sealed record ContributorStat(string Name, string Email, DateTimeOffset Date);

public sealed record MergeCommitInfo(
    string Hash,
    string Subject,
    string Author,
    DateTimeOffset Date,
    int Additions,
    int Deletions);
