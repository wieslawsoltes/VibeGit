namespace Ledger.Core;

public sealed record AuthorIdentity(string Name, string Email, int CommitCount);

public sealed record MailmapEntry(
    string CanonicalName,
    string CanonicalEmail,
    string? AliasName,
    string AliasEmail);

public sealed record MailmapSuggestion(
    string CanonicalName,
    string CanonicalEmail,
    IReadOnlyList<AuthorIdentity> Aliases,
    string Confidence);

public sealed record MailmapResult(bool Success, string Message);
