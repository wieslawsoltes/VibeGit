using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Ledger.App.ViewModels;
using Ledger.Core;
using Ledger.Services;
using System;
using System.Linq;

namespace Ledger.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
        KeyDown += OnKeyDown;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.InitializeAsync();
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        // Ctrl+[ = Navigate back
        if (e.Key == Key.OemOpenBrackets && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            viewModel.NavigateEditorBack();
            e.Handled = true;
        }
        // Ctrl+] = Navigate forward
        else if (e.Key == Key.OemCloseBrackets && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            viewModel.NavigateEditorForward();
            e.Handled = true;
        }
    }

    private async void OnSelectRepositoryClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.SelectRepoAsync(StorageProvider);
        }
    }

    private async void OnRefreshClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshAsync();
        }
    }

    private async void OnFetchAllClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.FetchAsync();
        }
    }

    private async void OnPullClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.PullAsync();
        }
    }

    private async void OnOpenTerminalClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.OpenRepoInTerminalAsync();
        }
    }

    private void OnCanvasToggleClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton toggle || toggle.Tag is not string canvasId || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        viewModel.ActiveCanvasId = canvasId;
    }

    private void OnToggleRadarEditorClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ToggleCanvasColumnVisibility("radar", "radar-editor");
        }
    }

    private void OnToggleFocusSidebarClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ToggleCanvasColumnVisibility("focus", "focus-sidebar");
        }
    }

    private void OnToggleFocusGraphClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ToggleCanvasColumnVisibility("focus", "focus-viz");
        }
    }

    private void OnToggleFocusEditorClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ToggleCanvasColumnVisibility("focus", "focus-editor");
        }
    }

    private void OnOpenSettingsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ActiveCanvasId = "focus";
            var focusCanvas = viewModel.Canvases.FirstOrDefault(canvas => string.Equals(canvas.Id, "focus", StringComparison.OrdinalIgnoreCase));
            var editorColumn = focusCanvas?.Columns.FirstOrDefault(column => string.Equals(column.Id, "focus-editor", StringComparison.OrdinalIgnoreCase));
            if (editorColumn?.Visible == false)
            {
                viewModel.ToggleCanvasColumnVisibility("focus", "focus-editor");
            }
            viewModel.FocusEditorTabIndex = MainWindowViewModel.SettingsTabIndex;
        }
    }

    private void OnEditorBackClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.NavigateEditorBack();
        }
    }

    private void OnEditorForwardClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.NavigateEditorForward();
        }
    }

    private async void OnCheckoutBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedBranchAsync();
        }
    }

    private async void OnCheckoutRemoteBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedRemoteBranchAsync();
        }
    }

    private async void OnCheckoutWorktreeClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedWorktreeAsync();
        }
    }

    private async void OnApplyWorktreeClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ApplySelectedWorktreeAsync();
        }
    }

    private async void OnRescueWorktreeClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RescueSelectedWorktreeAsync();
        }
    }

    private void OnOpenWorktreeInFinderClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.OpenSelectedWorktreeInFileManager();
        }
    }

    private async void OnDeleteWorktreeClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DeleteSelectedWorktreeAsync();
        }
    }

    private async void OnStageFileClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.StageSelectedUnstagedAsync();
        }
    }

    private async void OnUnstageFileClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.UnstageSelectedStagedAsync();
        }
    }

    private async void OnStageAllClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.StageAllAsync();
        }
    }

    private async void OnUnstageAllClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.UnstageAllAsync();
        }
    }

    private async void OnDiscardFileClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DiscardSelectedUnstagedAsync();
        }
    }

    private async void OnCommitClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CommitAsync();
        }
    }

    private async void OnPullCommitClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.PullAndCommitAsync();
        }
    }

    private async void OnApplyStashClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ApplySelectedStashAsync();
        }
    }

    private async void OnPopStashClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.PopSelectedStashAsync();
        }
    }

    private async void OnDropStashClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DropSelectedStashAsync();
        }
    }

    private async void OnStashToBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.StashToBranchAsync();
        }
    }

    private async void OnApplyStashToBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ApplyStashToBranchAsync();
        }
    }

    private async void OnRefreshPullRequestsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshAsync();
        }
    }

    private async void OnCheckoutPullRequestClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedPullRequestAsync();
        }
    }

    private async void OnMergePullRequestClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.MergeSelectedPullRequestAsync();
        }
    }

    private async void OnOpenPullRequestClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.OpenSelectedPullRequestAsync();
        }
    }

    private async void OnPullRequestDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.OpenSelectedPullRequestAsync();
        }
    }

    private async void OnBranchDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedBranchAsync();
        }
    }

    private async void OnRemoteBranchDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedRemoteBranchAsync();
        }
    }

    private async void OnWorktreeDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedWorktreeAsync();
        }
    }

    private async void OnStashDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ApplySelectedStashAsync();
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

    private async void OnRefreshPreviewClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshPreviewProvidersAsync();
        }
    }

    private async void OnAutoPreviewClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.AutoPreviewAsync();
        }
    }

    private async void OnPreviewSelectedClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.PreviewWithSelectedProviderAsync();
        }
    }

    private async void OnOpenPreviewUrlClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.OpenPreviewUrlAsync();
        }
    }

    private async void OnSwitchRecentRepoClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.SwitchToRecentRepoAsync(viewModel.SelectedRecentRepo);
        }
    }

    private async void OnRemoveRecentRepoClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RemoveRecentRepoAsync(viewModel.SelectedRecentRepo);
        }
    }

    private async void OnSwitchRecentRepoItemClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string path && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.SwitchToRecentRepoAsync(path);
        }
    }

    private async void OnRemoveRecentRepoItemClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string path && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RemoveRecentRepoAsync(path);
        }
    }

    private async void OnPluginEnabled(object? sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch toggle && toggle.Tag is PluginSettingsEntry plugin && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.EnablePluginAsync(plugin);
        }
    }

    private async void OnPluginDisabled(object? sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch toggle && toggle.Tag is PluginSettingsEntry plugin && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DisablePluginAsync(plugin);
        }
    }

    private void OnDismissBannerClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.DismissBanner();
        }
    }

    private void OnDismissToastClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is ToastMessage toast && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.RemoveToast(toast);
        }
    }

    private async void OnSwitchOpenRepoClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is RepoEntry repo && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.SwitchToRepoEntryAsync(repo);
        }
    }

    private async void OnCloseOpenRepoClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is RepoEntry repo && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CloseOpenRepoAsync(repo);
        }
    }

    private async void OnSwitchSiblingRepoClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is RepoEntry repo && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.SwitchToRepoEntryAsync(repo);
        }
    }

    private void OnAddCanvasColumnClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string canvasId && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.AddCanvasColumn(canvasId);
        }
    }

    private void OnAddCanvasClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.AddCanvas();
        }
    }

    private void OnRemoveCanvasClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string canvasId && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.RemoveCanvas(canvasId);
        }
    }

    private void OnMoveCanvasUpClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string canvasId && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.MoveCanvas(canvasId, -1);
        }
    }

    private void OnMoveCanvasDownClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string canvasId && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.MoveCanvas(canvasId, 1);
        }
    }

    private void OnRemoveCanvasColumnClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string canvasId && button.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.RemoveCanvasColumn(canvasId, column.Id);
        }
    }

    private void OnMoveCanvasColumnUpClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string canvasId && button.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.MoveCanvasColumn(canvasId, column.Id, -1);
        }
    }

    private void OnMoveCanvasColumnDownClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string canvasId && button.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.MoveCanvasColumn(canvasId, column.Id, 1);
        }
    }

    private void OnCanvasColumnVisibilityClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox && checkBox.Tag is string canvasId && checkBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ToggleCanvasColumnVisibility(canvasId, column.Id);
        }
    }

    private void OnCanvasColumnCollapsibleClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox && checkBox.Tag is string canvasId && checkBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.UpdateCanvasColumnCollapsible(canvasId, column.Id);
        }
    }

    private void OnCanvasColumnSlotTypeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox comboBox && comboBox.Tag is string canvasId && comboBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            var slotType = comboBox.SelectedItem?.ToString();
            viewModel.UpdateCanvasColumnSlotType(canvasId, column.Id, slotType);
        }
    }

    private void OnCanvasColumnPanelChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox comboBox && comboBox.Tag is string canvasId && comboBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            var panel = comboBox.SelectedItem?.ToString();
            viewModel.UpdateCanvasColumnPanel(canvasId, column.Id, panel);
        }
    }

    private void OnCanvasColumnLabelEdited(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.Tag is string canvasId && textBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.UpdateCanvasColumnLabel(canvasId, column.Id, textBox.Text);
        }
    }

    private void OnCanvasColumnIconEdited(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.Tag is string canvasId && textBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.UpdateCanvasColumnIcon(canvasId, column.Id, textBox.Text);
        }
    }

    private void OnCanvasColumnWidthEdited(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.Tag is string canvasId && textBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.UpdateCanvasColumnWidth(canvasId, column.Id, ParseNullableDouble(textBox.Text));
        }
    }

    private void OnCanvasColumnMinWidthEdited(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.Tag is string canvasId && textBox.DataContext is CanvasColumnConfig column && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.UpdateCanvasColumnMinWidth(canvasId, column.Id, ParseNullableDouble(textBox.Text));
        }
    }

    private void OnCanvasNameEdited(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.Tag is string canvasId && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.UpdateCanvasName(canvasId, textBox.Text);
        }
    }

    private void OnCanvasIconEdited(object? sender, RoutedEventArgs e)
    {
        if (sender is TextBox textBox && textBox.Tag is string canvasId && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.UpdateCanvasIcon(canvasId, textBox.Text);
        }
    }

    private void OnCanvasColumnResizeDragDelta(object? sender, VectorEventArgs e)
    {
        if (sender is not Thumb thumb || thumb.Tag is not string columnId || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        viewModel.ResizeCanvasColumn(columnId, e.Vector.X);
    }

    private static double? ParseNullableDouble(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return double.TryParse(value, out var parsed) ? parsed : null;
    }

    private async void OnCanvasColumnDragStart(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control || control.Tag is not string columnId)
        {
            return;
        }

        var data = new DataTransfer();
        data.Add(DataTransferItem.CreateText(columnId));
        await DragDrop.DoDragDropAsync(e, data, DragDropEffects.Move);
    }

    private void OnCanvasColumnDragOver(object? sender, DragEventArgs e)
    {
        if (!e.DataTransfer.Contains(DataFormat.Text))
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        e.DragEffects = DragDropEffects.Move;
    }

    private void OnCanvasColumnDrop(object? sender, DragEventArgs e)
    {
        if (sender is not Control control || control.Tag is not string targetId || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        var sourceId = e.DataTransfer.TryGetText();
        if (!string.IsNullOrWhiteSpace(sourceId))
        {
            viewModel.ReorderActiveCanvasColumn(sourceId, targetId);
        }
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

    private void OnToggleSidebarSectionsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ToggleSidebarSections();
        }
    }

    private void OnOpenStagingFromSidebarClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.OpenStagingFromSidebar();
        }
    }

    private void OnCreateBranchFromSidebarClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.OpenNewBranchDialog();
        }
    }

    private async void OnCreateWorktreeFromSidebarClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.OpenNewWorktreeDialog();
        }
    }

    private async void OnCreateNewBranchDialogClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CreateNewBranchFromDialogAsync();
        }
    }

    private void OnCancelNewBranchDialogClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.CloseNewBranchDialog();
        }
    }

    private async void OnCreateNewWorktreeDialogClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CreateWorktreeAsync();
        }
    }

    private void OnCancelNewWorktreeDialogClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.CloseNewWorktreeDialog();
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

    private async void OnLoadMoreCommitsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.LoadMoreCommitsAsync();
        }
    }

    private async void OnSidebarSectionDragStart(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control || control.Tag is not string sectionId)
        {
            return;
        }

        var data = new DataTransfer();
        data.Add(DataTransferItem.CreateText(sectionId));
        await DragDrop.DoDragDropAsync(e, data, DragDropEffects.Move);
        e.Handled = true;
    }

    private void OnSidebarSectionDragOver(object? sender, DragEventArgs e)
    {
        if (!e.DataTransfer.Contains(DataFormat.Text))
        {
            e.DragEffects = DragDropEffects.None;
            return;
        }

        e.DragEffects = DragDropEffects.Move;
    }

    private void OnSidebarSectionDrop(object? sender, DragEventArgs e)
    {
        if (sender is not Control target || target.Tag is not string targetId)
        {
            return;
        }

        var sourceId = e.DataTransfer.TryGetText();

        if (sourceId == targetId || SidebarSectionsPanel is null)
        {
            return;
        }

        var source = SidebarSectionsPanel.Children
            .OfType<Control>()
            .FirstOrDefault(child => child.Tag is string tag && string.Equals(tag, sourceId, StringComparison.Ordinal));

        if (source is null)
        {
            return;
        }

        var targetIndex = SidebarSectionsPanel.Children.IndexOf(target);
        var sourceIndex = SidebarSectionsPanel.Children.IndexOf(source);
        if (targetIndex < 0 || sourceIndex < 0)
        {
            return;
        }

        SidebarSectionsPanel.Children.RemoveAt(sourceIndex);
        if (sourceIndex < targetIndex)
        {
            targetIndex--;
        }

        SidebarSectionsPanel.Children.Insert(targetIndex, source);
    }
}
