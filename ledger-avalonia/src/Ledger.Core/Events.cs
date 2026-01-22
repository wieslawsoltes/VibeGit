namespace Ledger.Core;

public interface ILedgerEvent
{
    DateTimeOffset Timestamp { get; }
}

public sealed record RepoOpenedEvent(string Path, string Name, DateTimeOffset Timestamp) : ILedgerEvent;
public sealed record RepoClosedEvent(string Path, DateTimeOffset Timestamp) : ILedgerEvent;
public sealed record RepoSwitchedEvent(string? FromPath, string ToPath, DateTimeOffset Timestamp) : ILedgerEvent;

public sealed record GitCheckoutEvent(string Branch, DateTimeOffset Timestamp) : ILedgerEvent;
public sealed record GitCommitEvent(string Hash, string Message, DateTimeOffset Timestamp) : ILedgerEvent;
public sealed record GitPushEvent(string Branch, DateTimeOffset Timestamp) : ILedgerEvent;
public sealed record GitPullEvent(string Branch, DateTimeOffset Timestamp) : ILedgerEvent;
public sealed record GitStashEvent(string Action, DateTimeOffset Timestamp) : ILedgerEvent;
