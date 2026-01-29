using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Ledger.App.Models;

namespace Ledger.App.Views.Plugins;

public partial class TeamDashboardAppView : UserControl
{
    public TeamDashboardAppView()
    {
        InitializeComponent();
    }

    private async void OnRefreshClicked(object? sender, RoutedEventArgs e)
    {
        if (DataContext is PluginComponentContext context)
        {
            await context.ViewModel.RefreshAsync();
        }
    }
}
