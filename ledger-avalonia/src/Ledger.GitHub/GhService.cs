using System.Text.Json;
using Ledger.Core;
using Ledger.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Ledger.GitHub;

public sealed class GhService
{
    private readonly ProcessRunner _processRunner;
    private readonly ILogger<GhService> _logger;

    public GhService(ProcessRunner processRunner, ILogger<GhService> logger)
    {
        _processRunner = processRunner;
        _logger = logger;
    }

    public async Task<IReadOnlyList<PullRequestInfo>> GetPullRequestsAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            "gh",
            new[]
            {
                "pr", "list", "--state", "open",
                "--json",
                "number,title,author,headRefName,baseRefName,url,createdAt,updatedAt,additions,deletions,reviewDecision,comments,isDraft"
            },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load PRs: {Error}", result.StandardError);
            return Array.Empty<PullRequestInfo>();
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var docs = JsonSerializer.Deserialize<List<PullRequestListDto>>(result.StandardOutput, options) ?? new List<PullRequestListDto>();

        return docs.Select(dto => new PullRequestInfo(
            dto.Number,
            dto.Title ?? string.Empty,
            dto.Author?.Login ?? string.Empty,
            dto.HeadRefName ?? string.Empty,
            dto.BaseRefName ?? string.Empty,
            dto.Url ?? string.Empty,
            dto.IsDraft,
            dto.ReviewDecision ?? string.Empty,
            dto.Additions,
            dto.Deletions,
            dto.Comments?.TotalCount ?? 0,
            dto.CreatedAt,
            dto.UpdatedAt)).ToList();
    }

    public async Task<PullRequestDetail?> GetPullRequestDetailAsync(string repoPath, int number, CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            "gh",
            new[]
            {
                "pr", "view", number.ToString(),
                "--json",
                "number,title,body,author,state,reviewDecision,url,baseRefName,headRefName,additions,deletions,files,commits,createdAt,updatedAt,comments,reviews"
            },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load PR detail: {Error}", result.StandardError);
            return null;
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var dto = JsonSerializer.Deserialize<PullRequestDetailDto>(result.StandardOutput, options);
        if (dto is null)
        {
            return null;
        }

        var comments = dto.Comments?.Select(c => new PullRequestComment(
            c.Author?.Login ?? string.Empty,
            c.Body ?? string.Empty,
            c.CreatedAt)).ToList() ?? new List<PullRequestComment>();

        var reviews = dto.Reviews?.Select(r => new PullRequestReview(
            r.Author?.Login ?? string.Empty,
            r.State ?? string.Empty,
            r.Body ?? string.Empty,
            r.SubmittedAt)).ToList() ?? new List<PullRequestReview>();

        var files = dto.Files?.Select(f => new PullRequestFile(
            f.Path ?? string.Empty,
            f.Additions,
            f.Deletions)).ToList() ?? new List<PullRequestFile>();

        var commits = dto.Commits?.Select(c => new PullRequestCommit(
            c.Oid ?? string.Empty,
            c.MessageHeadline ?? string.Empty,
            c.Author?.Name ?? string.Empty,
            c.CommittedDate)).ToList() ?? new List<PullRequestCommit>();

        return new PullRequestDetail(
            dto.Number,
            dto.Title ?? string.Empty,
            dto.Body ?? string.Empty,
            dto.Author?.Login ?? string.Empty,
            dto.State ?? string.Empty,
            dto.ReviewDecision ?? string.Empty,
            dto.Url ?? string.Empty,
            dto.BaseRefName ?? string.Empty,
            dto.HeadRefName ?? string.Empty,
            dto.Additions,
            dto.Deletions,
            dto.Files?.Count ?? 0,
            dto.CreatedAt,
            dto.UpdatedAt,
            comments,
            reviews,
            files,
            commits);
    }

    public async Task<OperationResult> CheckoutPullRequestAsync(int number, CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            "gh",
            new[] { "pr", "checkout", number.ToString() },
            cancellationToken: cancellationToken);

        return result.ExitCode == 0
            ? OperationResult.Ok("Checked out PR.")
            : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> MergePullRequestAsync(int number, CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            "gh",
            new[] { "pr", "merge", number.ToString(), "--merge" },
            cancellationToken: cancellationToken);

        return result.ExitCode == 0
            ? OperationResult.Ok("Merged PR.")
            : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> CreatePullRequestAsync(
        string repoPath,
        string title,
        string? body,
        string headBranch,
        bool draft,
        CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "pr", "create", "--title", title, "--head", headBranch };

        if (!string.IsNullOrWhiteSpace(body))
        {
            args.Add("--body");
            args.Add(body);
        }
        else
        {
            args.Add("--body");
            args.Add("");
        }

        if (draft)
        {
            args.Add("--draft");
        }

        var result = await _processRunner.RunAsync("gh", args, cancellationToken: cancellationToken);

        return result.ExitCode == 0
            ? OperationResult.Ok($"Created PR for {headBranch}.")
            : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> ApprovePullRequestAsync(
        string repoPath,
        int number,
        string? comment,
        CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "pr", "review", number.ToString(), "--approve" };

        if (!string.IsNullOrWhiteSpace(comment))
        {
            args.Add("--body");
            args.Add(comment);
        }

        var result = await _processRunner.RunAsync("gh", args, cancellationToken: cancellationToken);

        return result.ExitCode == 0
            ? OperationResult.Ok("PR approved.")
            : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> RequestChangesPullRequestAsync(
        string repoPath,
        int number,
        string comment,
        CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "pr", "review", number.ToString(), "--request-changes", "--body", comment };

        var result = await _processRunner.RunAsync("gh", args, cancellationToken: cancellationToken);

        return result.ExitCode == 0
            ? OperationResult.Ok("Requested changes on PR.")
            : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> CommentOnPullRequestAsync(
        string repoPath,
        int number,
        string comment,
        CancellationToken cancellationToken = default)
    {
        var args = new List<string> { "pr", "review", number.ToString(), "--comment", "--body", comment };

        var result = await _processRunner.RunAsync("gh", args, cancellationToken: cancellationToken);

        return result.ExitCode == 0
            ? OperationResult.Ok("Comment added to PR.")
            : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<OperationResult> OpenUrlAsync(string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return OperationResult.Fail("Invalid URL.");
        }

        var result = await _processRunner.RunAsync("open", new[] { url }, cancellationToken: cancellationToken);
        return result.ExitCode == 0 ? OperationResult.Ok("Opened in browser.") : OperationResult.Fail(result.StandardError.Trim());
    }

    public async Task<string?> GetPullRequestDiffAsync(string repoPath, string headBranch, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(headBranch))
        {
            return null;
        }

        var result = await _processRunner.RunAsync(
            "gh",
            new[] { "pr", "diff", "--head", headBranch, "--patch" },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load PR diff: {Error}", result.StandardError);
            return null;
        }

        return result.StandardOutput;
    }

    public async Task<IReadOnlyList<PullRequestReviewComment>> GetPullRequestReviewCommentsAsync(
        string repoSlug,
        int number,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(repoSlug))
        {
            return Array.Empty<PullRequestReviewComment>();
        }

        var result = await _processRunner.RunAsync(
            "gh",
            new[]
            {
                "api",
                $"repos/{repoSlug}/pulls/{number}/comments",
                "--paginate"
            },
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            _logger.LogWarning("Failed to load PR review comments: {Error}", result.StandardError);
            return Array.Empty<PullRequestReviewComment>();
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var dtos = JsonSerializer.Deserialize<List<PullRequestReviewCommentDto>>(result.StandardOutput, options)
            ?? new List<PullRequestReviewCommentDto>();

        return dtos.Select(dto => new PullRequestReviewComment(
            dto.User?.Login ?? string.Empty,
            dto.Body ?? string.Empty,
            dto.Path ?? string.Empty,
            dto.Line,
            dto.CreatedAt)).ToList();
    }

    private sealed class PullRequestListDto
    {
        public int Number { get; set; }
        public string? Title { get; set; }
        public AuthorDto? Author { get; set; }
        public string? HeadRefName { get; set; }
        public string? BaseRefName { get; set; }
        public string? Url { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public string? ReviewDecision { get; set; }
        public CommentsDto? Comments { get; set; }
        public bool IsDraft { get; set; }
    }

    private sealed class PullRequestDetailDto
    {
        public int Number { get; set; }
        public string? Title { get; set; }
        public string? Body { get; set; }
        public AuthorDto? Author { get; set; }
        public string? State { get; set; }
        public string? ReviewDecision { get; set; }
        public string? Url { get; set; }
        public string? BaseRefName { get; set; }
        public string? HeadRefName { get; set; }
        public int Additions { get; set; }
        public int Deletions { get; set; }
        public List<PullRequestFileDto>? Files { get; set; }
        public List<PullRequestCommitDto>? Commits { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset UpdatedAt { get; set; }
        public List<PullRequestCommentDto>? Comments { get; set; }
        public List<PullRequestReviewDto>? Reviews { get; set; }
    }

    private sealed class AuthorDto
    {
        public string? Login { get; set; }
        public string? Name { get; set; }
    }

    private sealed class CommentsDto
    {
        public int TotalCount { get; set; }
    }

    private sealed class PullRequestCommentDto
    {
        public AuthorDto? Author { get; set; }
        public string? Body { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    private sealed class PullRequestReviewDto
    {
        public AuthorDto? Author { get; set; }
        public string? State { get; set; }
        public string? Body { get; set; }
        public DateTimeOffset SubmittedAt { get; set; }
    }

    private sealed class PullRequestReviewCommentDto
    {
        public AuthorDto? User { get; set; }
        public string? Body { get; set; }
        public string? Path { get; set; }
        public int? Line { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }

    private sealed class PullRequestFileDto
    {
        public string? Path { get; set; }
        public int Additions { get; set; }
        public int Deletions { get; set; }
    }

    private sealed class PullRequestCommitDto
    {
        public string? Oid { get; set; }
        public string? MessageHeadline { get; set; }
        public AuthorDto? Author { get; set; }
        public DateTimeOffset CommittedDate { get; set; }
    }
}
