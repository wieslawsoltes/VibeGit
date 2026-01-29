using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Ledger.App.ViewModels;

namespace Ledger.App.Views.Plugins;

public partial class StandupNotesPanelView : UserControl
{
    public StandupNotesPanelView()
    {
        InitializeComponent();
    }

    protected override void OnDetachedFromLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromLogicalTree(e);
        if (DataContext is StandupNotesPanelViewModel viewModel)
        {
            viewModel.Dispose();
        }
    }

    private void OnPreviousDayClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is StandupNotesPanelViewModel viewModel)
        {
            viewModel.GoToPreviousDay();
        }
    }

    private void OnNextDayClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is StandupNotesPanelViewModel viewModel)
        {
            viewModel.GoToNextDay();
        }
    }

    private void OnTodayClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is StandupNotesPanelViewModel viewModel)
        {
            viewModel.GoToToday();
        }
    }

    private async void OnRefreshClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is StandupNotesPanelViewModel viewModel)
        {
            await viewModel.RefreshAsync();
        }
    }

    private async void OnCopyClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is StandupNotesPanelViewModel viewModel)
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            await viewModel.CopyAsync(clipboard);
        }
    }
}
