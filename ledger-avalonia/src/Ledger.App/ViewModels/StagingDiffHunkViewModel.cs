using Ledger.Core;
using System.Collections.Generic;

namespace Ledger.App.ViewModels;

public sealed class StagingDiffHunkViewModel
{
    public StagingDiffHunkViewModel(int index, StagingDiffHunk hunk)
    {
        Index = index;
        Hunk = hunk;
    }

    public int Index { get; }
    public StagingDiffHunk Hunk { get; }
    public string Header => Hunk.Header;
    public IReadOnlyList<StagingDiffLine> Lines => Hunk.Lines;
}
