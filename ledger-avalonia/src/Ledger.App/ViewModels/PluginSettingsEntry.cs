using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Core;
using System.Collections.Generic;
using System.Linq;

namespace Ledger.App.ViewModels;

public partial class PluginSettingsEntry : ObservableObject
{
    public PluginSettingsEntry(PluginManifest manifest, bool isEnabled)
    {
        Id = manifest.Id;
        Name = manifest.Name;
        Description = $"Type: {manifest.Type}";
        Type = manifest.Type;
        Permissions = manifest.Permissions.ToList();
        PermissionsText = Permissions.Count == 0
            ? "No permissions requested"
            : string.Join(", ", Permissions.Select(p => p.ToString().ToLowerInvariant()));
        IsEnabled = isEnabled;
    }

    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public PluginType Type { get; }
    public IReadOnlyList<PluginPermission> Permissions { get; }
    public string PermissionsText { get; }

    [ObservableProperty]
    private bool _isEnabled;
}
