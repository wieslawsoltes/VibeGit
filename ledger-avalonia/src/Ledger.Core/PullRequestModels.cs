namespace Ledger.Core;

public sealed record PullRequestInfo(
    int Number,
    string Title,
    string Author,
    string HeadRef,
    string BaseRef,
    string Url,
    bool IsDraft,
    string ReviewDecision,
    int Additions,
    int Deletions,
    int Comments,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record PullRequestDetail(
    int Number,
    string Title,
    string Body,
    string Author,
    string State,
    string ReviewDecision,
    string Url,
    string BaseRef,
    string HeadRef,
    int Additions,
    int Deletions,
    int FilesChanged,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<PullRequestComment> Comments,
    IReadOnlyList<PullRequestReview> Reviews,
    IReadOnlyList<PullRequestFile> Files,
    IReadOnlyList<PullRequestCommit> Commits);

public sealed record PullRequestComment(
    string Author,
    string Body,
    DateTimeOffset CreatedAt);

public sealed record PullRequestReview(
    string Author,
    string State,
    string Body,
    DateTimeOffset SubmittedAt);

public sealed record PullRequestFile(
    string Path,
    int Additions,
    int Deletions);

public sealed record PullRequestCommit(
    string Sha,
    string Message,
    string Author,
    DateTimeOffset Date);

public sealed record PullRequestReviewComment(
    string Author,
    string Body,
    string Path,
    int? Line,
    DateTimeOffset CreatedAt);
