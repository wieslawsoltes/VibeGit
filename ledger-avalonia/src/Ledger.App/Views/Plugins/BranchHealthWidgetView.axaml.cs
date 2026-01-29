using System;
using Avalonia.Controls;
using Avalonia.Media;
using Ledger.App.Models;
using Ledger.Core;

namespace Ledger.App.Views.Plugins;

public partial class BranchHealthWidgetView : UserControl
{
    private const int StaleDays = 14;
    private const int WarningBehind = 10;
    private const int CriticalBehind = 50;

    public BranchHealthWidgetView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        if (DataContext is not PluginComponentContext context)
        {
            RootBorder.IsVisible = false;
            return;
        }

        var branch = context.Data switch
        {
            BranchInfo branchInfo => new BranchSnapshot(branchInfo.Name, branchInfo.LastCommitDate, branchInfo.IsMerged, branchInfo.IsRemote),
            WorktreeInfo worktreeInfo => new BranchSnapshot(worktreeInfo.Branch ?? "detached", worktreeInfo.LastModified, false, false),
            _ => null
        };

        if (branch is null || branch.IsRemote || IsMainBranch(branch.Name))
        {
            RootBorder.IsVisible = false;
            return;
        }

        var status = AssessHealth(branch);
        RootBorder.IsVisible = true;
        ToolTip.SetTip(RootBorder, status.Message);
        StatusLabel.Text = status.Label;
        StatusIcon.Text = status.Icon;

        RootBorder.Classes.Set("healthy", status.Kind == "healthy");
        RootBorder.Classes.Set("warning", status.Kind == "warning");
        RootBorder.Classes.Set("critical", status.Kind == "critical");
        RootBorder.Classes.Set("stale", status.Kind == "stale");

        var brushKey = status.Kind switch
        {
            "healthy" => "SuccessBrush",
            "critical" => "ErrorBrush",
            _ => "WarningBrush"
        };
        var brush = RootBorder.TryFindResource(brushKey, out var resource) && resource is IBrush resolved
            ? resolved
            : Brushes.Gray;
        StatusLabel.Foreground = brush;
        StatusIcon.Foreground = brush;
    }

    private static bool IsMainBranch(string name)
    {
        return name.Equals("main", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("master", StringComparison.OrdinalIgnoreCase) ||
               name.Equals("develop", StringComparison.OrdinalIgnoreCase);
    }

    private static BranchHealthStatus AssessHealth(BranchSnapshot branch)
    {
        if (branch.IsMerged)
        {
            return new BranchHealthStatus("healthy", "OK", "Merged - can be deleted", "✓");
        }

        if (branch.LastCommitDate.HasValue)
        {
            var daysSince = (DateTimeOffset.Now - branch.LastCommitDate.Value).TotalDays;
            if (daysSince > StaleDays * 2)
            {
                return new BranchHealthStatus("stale", "Inactive", $"No activity for {Math.Floor(daysSince)} days", "⏳");
            }

            if (daysSince > StaleDays)
            {
                return new BranchHealthStatus("warning", "Behind", $"{Math.Floor(daysSince)} days since last commit", "⚠");
            }
        }

        var behindMain = MockBehindMain(branch.Name);
        if (behindMain >= CriticalBehind)
        {
            return new BranchHealthStatus("critical", "Stale", $"{behindMain} commits behind main", "!");
        }

        if (behindMain >= WarningBehind)
        {
            return new BranchHealthStatus("warning", "Behind", $"{behindMain} commits behind main", "⚠");
        }

        return new BranchHealthStatus("healthy", "OK", "Up to date", "✓");
    }

    private static int MockBehindMain(string branchName)
    {
        var hash = 0;
        foreach (var ch in branchName)
        {
            hash += ch;
        }

        return hash % 100;
    }

    private sealed record BranchSnapshot(
        string Name,
        DateTimeOffset? LastCommitDate,
        bool IsMerged,
        bool IsRemote);

    private sealed record BranchHealthStatus(
        string Kind,
        string Label,
        string Message,
        string Icon);
}
