using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Ledger.App.ViewModels;
using Ledger.Core;
using Ledger.Services;
using System;

namespace Ledger.App.Views.Controls;

public partial class VizSlot : UserControl
{
    public VizSlot()
    {
        InitializeComponent();
    }

    private void OnGraphCommitSelected(object? sender, CommitInfo commit)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.SelectedCommit = commit;
        }
    }

    private void OnGraphCommitDoubleClicked(object? sender, CommitInfo commit)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.SelectedCommit = commit;
        }
    }

    private async void OnCopyCommitHashClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel || viewModel.SelectedCommit is null)
        {
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is not null)
        {
            await topLevel.Clipboard.SetTextAsync(viewModel.SelectedCommit.Hash);
        }
    }

    private void OnResetGraphWidthClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ResetGraphColumn("graph");
        }
    }

    private void OnResetGraphColumnsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ResetGraphColumns();
        }
    }

    private void OnGraphResizeDragDelta(object? sender, VectorEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (sender is not Thumb thumb || thumb.Tag is not string column)
        {
            return;
        }

        viewModel.MarkGraphColumnUserResized(column);

        var delta = e.Vector.X;
        const double minGraph = 40;
        const double minRefs = 80;
        const double minMessage = 180;
        const double minMeta = 140;

        switch (column)
        {
            case "graph":
                viewModel.GraphGraphWidth = Math.Max(minGraph, viewModel.GraphGraphWidth + delta);
                break;
            case "refs":
                viewModel.GraphRefsWidth = Math.Max(minRefs, viewModel.GraphRefsWidth + delta);
                break;
            case "message":
                viewModel.GraphMessageWidth = Math.Max(minMessage, viewModel.GraphMessageWidth + delta);
                break;
            case "meta":
                viewModel.GraphMetaWidth = Math.Max(minMeta, viewModel.GraphMetaWidth + delta);
                break;
        }
    }

    private void OnGraphResizeDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (sender is not Thumb thumb || thumb.Tag is not string column)
        {
            return;
        }

        viewModel.ResetGraphColumn(column);
    }

    private void OnExpandAllCommitDiffFilesClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ExpandAllCommitDiffFiles();
        }
    }

    private void OnCollapseAllCommitDiffFilesClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.CollapseAllCommitDiffFiles();
        }
    }

    private async void OnCheckoutCommitClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedCommitAsync();
        }
    }

    private async void OnResetCommitSoftClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ResetSelectedCommitAsync(GitWriteService.ResetMode.Soft);
        }
    }

    private async void OnResetCommitMixedClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ResetSelectedCommitAsync(GitWriteService.ResetMode.Mixed);
        }
    }

    private async void OnResetCommitHardClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ResetSelectedCommitAsync(GitWriteService.ResetMode.Hard);
        }
    }

    private async void OnOpenRepoInTerminalClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.OpenRepoInTerminalAsync();
        }
    }

    private async void OnCommitRefPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Border border || border.Tag is not string reference)
        {
            return;
        }

        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel?.Clipboard is not null)
        {
            await topLevel.Clipboard.SetTextAsync(reference);
        }

        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.StatusMessage = $"Copied ref: {reference}";
            viewModel.AddStatus($"Copied ref: {reference}");
        }
    }

    private void OnCommitDiffFileExpanded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (sender is Expander expander && expander.Tag is string path)
        {
            if (!viewModel.ExpandedCommitDiffFiles.Contains(path))
            {
                viewModel.ExpandedCommitDiffFiles.Add(path);
            }
        }
    }

    private void OnCommitDiffFileCollapsed(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (sender is Expander expander && expander.Tag is string path)
        {
            if (viewModel.ExpandedCommitDiffFiles.Contains(path))
            {
                viewModel.ExpandedCommitDiffFiles.Remove(path);
            }
        }
    }

    private async void OnRefreshAnalyticsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshAnalyticsAsync();
        }
    }

    private async void OnRefreshErdClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshErdAsync();
        }
    }
}
