namespace Ledger.Core;

public sealed record WorkingFile(
    string Path,
    string Status,
    bool IsStaged,
    bool IsUntracked,
    int Additions = 0,
    int Deletions = 0);

public sealed record WorkingStatus(
    IReadOnlyList<WorkingFile> Staged,
    IReadOnlyList<WorkingFile> Unstaged);
