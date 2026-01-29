using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Core;

namespace Ledger.App.ViewModels;

public partial class PluginNavItemEntry : ObservableObject
{
    public PluginNavItemEntry(PluginNavItem item, bool isActive)
    {
        Id = item.Id;
        Label = item.Label;
        Icon = item.Icon ?? string.Empty;
        IsActive = isActive;
    }

    public string Id { get; }
    public string Label { get; }
    public string Icon { get; }

    [ObservableProperty]
    private bool _isActive;
}
