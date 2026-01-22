using System.Collections.Generic;

namespace Ledger.App.ViewModels;

public sealed record PullRequestThread(string Author, IReadOnlyList<PullRequestTimelineItem> Items);
