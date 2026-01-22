namespace Ledger.Core;

public sealed record StashFile(
    string Path,
    int Additions,
    int Deletions,
    string Status);
