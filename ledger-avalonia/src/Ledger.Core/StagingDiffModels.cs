namespace Ledger.Core;

public sealed record StagingFileDiff(
    string FilePath,
    string? OldPath,
    StagingFileDiffStatus Status,
    bool IsBinary,
    int Additions,
    int Deletions,
    IReadOnlyList<StagingDiffHunk> Hunks);

public enum StagingFileDiffStatus
{
    Modified,
    Added,
    Deleted,
    Renamed,
    Untracked
}

public sealed record StagingDiffHunk(
    string Header,
    int OldStart,
    int OldLines,
    int NewStart,
    int NewLines,
    string RawPatch,
    IReadOnlyList<StagingDiffLine> Lines);

public sealed record StagingDiffLine(
    StagingDiffLineType Type,
    string Content,
    int LineIndex,
    int? OldLineNumber,
    int? NewLineNumber);

public enum StagingDiffLineType
{
    Context,
    Add,
    Delete
}
