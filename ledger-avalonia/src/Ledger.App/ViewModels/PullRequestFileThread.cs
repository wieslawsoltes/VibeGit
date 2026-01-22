using Ledger.Core;
using System.Collections.Generic;

namespace Ledger.App.ViewModels;

public sealed record PullRequestFileThread(
    string Path,
    int Additions,
    int Deletions,
    IReadOnlyList<PullRequestReviewComment> Comments);
