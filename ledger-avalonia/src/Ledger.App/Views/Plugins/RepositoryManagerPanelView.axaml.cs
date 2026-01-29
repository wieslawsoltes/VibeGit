using Avalonia.Controls;
using Avalonia.Interactivity;
using Ledger.App.Models;
using Ledger.Core;

namespace Ledger.App.Views.Plugins;

public partial class RepositoryManagerPanelView : UserControl
{
    public RepositoryManagerPanelView()
    {
        InitializeComponent();
    }

    private async void OnSwitchRepoClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not PluginComponentContext context)
        {
            return;
        }

        if (sender is Control control && control.Tag is RepoEntry repo)
        {
            await context.ViewModel.SwitchToRepoEntryAsync(repo);
        }
    }
}
