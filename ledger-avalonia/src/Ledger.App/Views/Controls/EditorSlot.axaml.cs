using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Ledger.App.ViewModels;
using Ledger.Core;
using System;
using System.Collections;
using System.Linq;

namespace Ledger.App.Views.Controls;

public partial class EditorSlot : UserControl
{
    private (int HunkIndex, int LineIndex)? _lastStagingLine;

    public EditorSlot()
    {
        InitializeComponent();
    }

    private async void OnStageFileClicked(object? sender, RoutedEventArgs e)
    {
        if (!TrySelectWorkingFile(sender, isStagedFile: false, out var viewModel))
        {
            return;
        }

        await viewModel.StageSelectedUnstagedAsync();
    }

    private async void OnUnstageFileClicked(object? sender, RoutedEventArgs e)
    {
        if (!TrySelectWorkingFile(sender, isStagedFile: true, out var viewModel))
        {
            return;
        }

        await viewModel.UnstageSelectedStagedAsync();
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
        if (!TrySelectWorkingFile(sender, isStagedFile: false, out var viewModel))
        {
            return;
        }

        await viewModel.DiscardSelectedUnstagedAsync();
    }

    private async void OnStartEditFileClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.StartEditSelectedFileAsync();
        }
    }

    private async void OnSaveEditFileClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.SaveEditSelectedFileAsync();
        }
    }

    private void OnCancelEditFileClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.CancelEditSelectedFile();
        }
    }

    private async void OnStagingEditKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            viewModel.CancelEditSelectedFile();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.S && e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            await viewModel.SaveEditSelectedFileAsync();
            e.Handled = true;
        }
    }

    private async void OnEditorSlotKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (viewModel.FocusEditorTabIndex != MainWindowViewModel.ChangesTabIndex || viewModel.IsEditingStagingFile)
        {
            return;
        }

        if (IsTextInputFocused())
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            viewModel.ClearStagingDiscardConfirm();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None && viewModel.HasStagingDiscardConfirm)
        {
            var confirmed = await viewModel.ConfirmStagingDiscardAsync();
            e.Handled = confirmed;
        }
    }

    private async void OnOpenPullRequestFileOnGitHubClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.OpenSelectedPullRequestFileAsync();
        }
    }

    private void OnAiProviderHeaderClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control control && control.Tag is AiProviderEntry entry)
        {
            entry.IsExpanded = !entry.IsExpanded;
        }
    }

    private async void OnAiProviderSaveClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Control control &&
            control.Tag is AiProviderEntry entry)
        {
            await viewModel.SaveAiProviderAsync(entry);
        }
    }

    private async void OnAiProviderRemoveClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Control control &&
            control.Tag is AiProviderEntry entry)
        {
            await viewModel.RemoveAiProviderAsync(entry);
        }
    }

    private async void OnAiProviderDisableClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Control control &&
            control.Tag is AiProviderEntry entry)
        {
            await viewModel.DisableAiProviderAsync(entry);
        }
    }

    private async void OnAiProviderDefaultClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Control control &&
            control.Tag is AiProviderEntry entry)
        {
            await viewModel.SetDefaultAiProviderAsync(entry);
        }
    }

    private async void OnAiProviderTestClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Control control &&
            control.Tag is AiProviderEntry entry)
        {
            await viewModel.TestAiProviderAsync(entry);
        }
    }

    private async void OnAiProviderLinkClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Control control &&
            control.Tag is AiProviderEntry entry)
        {
            await viewModel.OpenExternalUrlAsync(entry.Link);
        }
    }

    private async void OnAiClearHistoryClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ClearAiUsageHistoryAsync();
        }
    }

    private async void OnCopyPullRequestCommentClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Control control && control.Tag is string body)
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel?.Clipboard is not null)
            {
                await topLevel.Clipboard.SetTextAsync(body);
            }
        }
    }

    private async void OnStageSelectedLinesClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.StageSelectedLinesAsync();
        }
    }

    private async void OnUnstageSelectedLinesClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.UnstageSelectedLinesAsync();
        }
    }

    private async void OnDiscardSelectedLinesClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DiscardSelectedLinesAsync();
        }
    }

    private async void OnStageHunkClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Button button &&
            button.Tag is int hunkIndex)
        {
            await viewModel.StageHunkAsync(hunkIndex);
        }
    }

    private async void OnUnstageHunkClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Button button &&
            button.Tag is int hunkIndex)
        {
            await viewModel.UnstageHunkAsync(hunkIndex);
        }
    }

    private async void OnDiscardHunkClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel &&
            sender is Button button &&
            button.Tag is int hunkIndex)
        {
            await viewModel.DiscardHunkAsync(hunkIndex);
        }
    }

    private void OnStagingLineSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (sender is not ListBox listBox || listBox.Tag is not int hunkIndex)
        {
            return;
        }

        var selected = listBox.SelectedItems?
            .OfType<StagingDiffLine>()
            .Select(line => line.LineIndex)
            .ToList() ?? new();

        viewModel.UpdateStagingLineSelection(hunkIndex, selected);
    }

    private void OnStagingLinePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control control || control.DataContext is not StagingDiffLine line)
        {
            return;
        }

        if (line.Type == StagingDiffLineType.Context)
        {
            e.Handled = true;
            return;
        }

        var listBox = control.FindAncestorOfType<ListBox>();
        if (listBox?.Tag is not int hunkIndex || listBox.SelectedItems is not IList selectedItems)
        {
            return;
        }

        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) && _lastStagingLine is { } last && last.HunkIndex == hunkIndex)
        {
            var start = Math.Min(last.LineIndex, line.LineIndex);
            var end = Math.Max(last.LineIndex, line.LineIndex);

            selectedItems.Clear();
            foreach (var item in listBox.Items)
            {
                if (item is StagingDiffLine diffLine &&
                    diffLine.Type != StagingDiffLineType.Context &&
                    diffLine.LineIndex >= start &&
                    diffLine.LineIndex <= end &&
                    !selectedItems.Contains(diffLine))
                {
                    selectedItems.Add(diffLine);
                }
            }

            e.Handled = true;
        }

        _lastStagingLine = (hunkIndex, line.LineIndex);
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

    private async void OnBranchDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedBranchAsync();
        }
    }

    private async void OnWorktreeDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CheckoutSelectedWorktreeAsync();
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

    private async void OnStashDoubleTapped(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ApplySelectedStashAsync();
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

    private async void OnRefreshAnalyticsClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshAnalyticsAsync();
        }
    }

    private async void OnRefreshMailmapClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RefreshMailmapAsync();
        }
    }

    private async void OnAddMailmapEntryClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.AddMailmapEntryAsync();
        }
    }

    private async void OnRemoveMailmapEntryClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is MailmapEntry entry && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RemoveMailmapEntryAsync(entry);
        }
    }

    private async void OnApplyMailmapSuggestionClicked(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is MailmapSuggestion suggestion && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ApplyMailmapSuggestionAsync(suggestion);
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
            await viewModel.RequestEnablePluginAsync(plugin);
        }
    }

    private async void OnPluginDisabled(object? sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch toggle && toggle.Tag is PluginSettingsEntry plugin && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DisablePluginAsync(plugin);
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

    private static double? ParseNullableDouble(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return double.TryParse(value, out var parsed) ? parsed : null;
    }

    // Discard All handler
    private async void OnDiscardAllClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DiscardAllUnstagedAsync();
        }
    }

    // Branch action handlers
    private async void OnDeleteBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.DeleteSelectedBranchAsync();
        }
    }

    private void OnStartRenameBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.StartRenamingBranch();
        }
    }

    private async void OnRenameBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RenameBranchAsync();
        }
    }

    private void OnCancelRenameBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.CancelRenamingBranch();
        }
    }

    private async void OnPushBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.PushSelectedBranchAsync();
        }
    }

    private void OnStartCreatePrFromBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.StartCreatingPrFromBranch();
        }
    }

    private async void OnCreatePrFromBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CreatePullRequestFromBranchAsync();
        }
    }

    private void OnCancelCreatePrFromBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.CancelCreatingPrFromBranch();
        }
    }

    private void OnBranchDiffPreviewClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.BranchDiffMode = "PR Preview";
        }
    }

    private void OnBranchDiffDiffClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.BranchDiffMode = "Two-dot (A..B)";
        }
    }

    private void OnBranchDiffChangesClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.BranchDiffMode = "Three-dot (A...B)";
        }
    }

    // Worktree action handlers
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

    private async void OnCreateWorktreeClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.OpenNewWorktreeDialog();
        }
    }

    // PR review action handlers
    private async void OnApprovePrClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ApprovePullRequestAsync();
        }
    }

    private async void OnRequestChangesPrClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.RequestChangesPullRequestAsync();
        }
    }

    private async void OnCommentOnPrClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CommentOnPullRequestAsync();
        }
    }

    // New handlers for 100% feature parity

    private async void OnCreateStashClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.CreateStashAsync();
        }
    }

    private async void OnAmendCommitClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.AmendCommitAsync();
        }
    }

    private async void OnFetchBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.FetchSelectedBranchAsync();
        }
    }

    private async void OnMergeBranchClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.MergeSelectedBranchAsync();
        }
    }

    private async void OnResetToCommitClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ResetToSelectedCommitAsync();
        }
    }

    private async void OnCheckoutCommitClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel && viewModel.SelectedCommit is not null)
        {
            await viewModel.CheckoutCommitAsync(viewModel.SelectedCommit.Hash);
        }
    }

    private async void OnResetSoftClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ResetMode = "Soft";
            await viewModel.ResetToSelectedCommitAsync();
        }
    }

    private async void OnResetMixedClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ResetMode = "Mixed";
            await viewModel.ResetToSelectedCommitAsync();
        }
    }

    private async void OnResetHardClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ResetMode = "Hard";
            await viewModel.ResetToSelectedCommitAsync();
        }
    }

    private async void OnCommitAnywayClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ShowBehindPrompt = false;
            await viewModel.CommitAsync(force: true);
        }
    }

    private void OnCancelBehindPromptClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainWindowViewModel viewModel)
        {
            viewModel.ShowBehindPrompt = false;
        }
    }

    private void OnStagedFileClicked(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (sender is Border border && border.DataContext is WorkingFile file && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.SelectedStagedFile = file;
            viewModel.SelectedUnstagedFile = null;
        }
    }

    private void OnUnstagedFileClicked(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (sender is Border border && border.DataContext is WorkingFile file && DataContext is MainWindowViewModel viewModel)
        {
            viewModel.SelectedUnstagedFile = file;
            viewModel.SelectedStagedFile = null;
        }
    }

    private bool TrySelectWorkingFile(object? sender, bool isStagedFile, out MainWindowViewModel viewModel)
    {
        if (DataContext is not MainWindowViewModel vm)
        {
            viewModel = null!;
            return false;
        }

        viewModel = vm;
        if (sender is Control control && control.Tag is WorkingFile file)
        {
            if (isStagedFile)
            {
                viewModel.SelectedStagedFile = file;
                viewModel.SelectedUnstagedFile = null;
            }
            else
            {
                viewModel.SelectedUnstagedFile = file;
                viewModel.SelectedStagedFile = null;
            }
        }

        return true;
    }

    private bool IsTextInputFocused()
    {
        var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        return focused is TextBox or ComboBox;
    }
}
