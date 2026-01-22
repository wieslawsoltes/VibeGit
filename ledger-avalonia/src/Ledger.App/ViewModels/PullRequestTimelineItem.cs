using System;

namespace Ledger.App.ViewModels;

public sealed record PullRequestTimelineItem(
    string Kind,
    string Author,
    string Body,
    string? State,
    DateTimeOffset Date);
