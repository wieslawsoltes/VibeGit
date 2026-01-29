namespace Ledger.Core;

public sealed record BranchInfo(
    string Name,
    bool IsCurrent,
    bool IsRemote,
    bool IsMerged,
    bool IsLocalOnly,
    string CommitHash,
    string Subject,
    DateTimeOffset? LastCommitDate,
    DateTimeOffset? FirstCommitDate,
    int CommitCount);

public sealed record WorktreeInfo(
    string Path,
    string Head,
    string? Branch,
    int ChangedFiles,
    int Additions,
    int Deletions,
    bool IsCurrent,
    DateTimeOffset? LastModified,
    bool IsWorkingFolder = false);

public sealed record CommitInfo(
    string Hash,
    string ShortHash,
    string Subject,
    string Author,
    DateTimeOffset Date,
    IReadOnlyList<string> Parents,
    IReadOnlyList<string> Refs,
    bool IsMerge,
    int? FilesChanged,
    int? Additions,
    int? Deletions);

public sealed record StashInfo(
    string Reference,
    string Message,
    DateTimeOffset Date,
    string Branch = "",
    bool IsRedundant = false);
