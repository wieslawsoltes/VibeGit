namespace Ledger.Core;

public sealed record RepoEntry
{
    public string Path { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsOpen { get; init; }
    public bool IsSwitching { get; init; }
}
