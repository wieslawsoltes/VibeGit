namespace Ledger.Core;

public sealed record CommitDiff(
    string Hash,
    string Message,
    string Author,
    DateTimeOffset Date,
    int TotalAdditions,
    int TotalDeletions,
    IReadOnlyList<CommitDiffFile> Files,
    string RawText);

public sealed record CommitDiffFile(
    string Path,
    string? OldPath,
    CommitDiffFileStatus Status,
    int Additions,
    int Deletions,
    bool IsBinary,
    IReadOnlyList<CommitDiffHunk> Hunks);

public enum CommitDiffFileStatus
{
    Modified,
    Added,
    Deleted,
    Renamed
}

public sealed record CommitDiffHunk(
    int OldStart,
    int OldLines,
    int NewStart,
    int NewLines,
    string Header,
    IReadOnlyList<CommitDiffLine> Lines);

public sealed record CommitDiffLine(
    CommitDiffLineType Type,
    int? OldLineNumber,
    int? NewLineNumber,
    string Content);

public enum CommitDiffLineType
{
    Context,
    Add,
    Delete
}
