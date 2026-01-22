namespace Ledger.Core;

public sealed record PreviewProviderInfo(string Id, string Name, bool IsAvailable, string Reason);

public sealed record PreviewResult(bool Success, string Message, string? Url, string? ProviderId);
