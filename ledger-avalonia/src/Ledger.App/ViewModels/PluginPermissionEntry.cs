using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.App.Models;
using Ledger.Core;

namespace Ledger.App.ViewModels;

public partial class PluginPermissionEntry : ObservableObject
{
    public PluginPermissionEntry(PluginPermission permission, bool isGranted = true)
    {
        Permission = permission;
        var info = PluginPermissionCatalog.Get(permission);
        Label = info.Label;
        Description = info.Description;
        Risk = info.Risk;
        IsGranted = isGranted;
    }

    public PluginPermission Permission { get; }
    public string Label { get; }
    public string Description { get; }
    public string Risk { get; }

    [ObservableProperty]
    private bool _isGranted;
}
