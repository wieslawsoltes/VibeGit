using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.App.Models;
using Ledger.Core;
using System.Collections.Generic;
using System.Linq;

namespace Ledger.App.ViewModels;

public partial class PluginSettingsEntry : ObservableObject
{
    public PluginSettingsEntry(PluginManifest manifest, bool isEnabled, PluginInstallSourceType installSource)
    {
        Id = manifest.Id;
        Name = manifest.Name;
        Version = string.IsNullOrWhiteSpace(manifest.Version) ? "0.0.0" : manifest.Version;
        Description = string.IsNullOrWhiteSpace(manifest.Description)
            ? $"{manifest.Type} plugin"
            : manifest.Description;
        Author = manifest.Author ?? string.Empty;
        Homepage = manifest.Homepage ?? string.Empty;
        Icon = manifest.Icon ?? string.Empty;
        IconTooltip = string.IsNullOrWhiteSpace(manifest.IconTooltip) ? manifest.Name : manifest.IconTooltip;
        IconOrder = manifest.IconOrder ?? int.MaxValue;
        Type = manifest.Type;
        TypeLabel = manifest.Type.ToString();
        Component = manifest.Component ?? string.Empty;
        PanelTitle = manifest.PanelTitle ?? string.Empty;
        PanelSize = string.IsNullOrWhiteSpace(manifest.PanelSize) ? "medium" : manifest.PanelSize;
        PanelPosition = string.IsNullOrWhiteSpace(manifest.PanelPosition) ? "center" : manifest.PanelPosition;
        PanelAllowMultiple = manifest.PanelAllowMultiple ?? false;
        PanelClosable = manifest.PanelClosable ?? true;
        PanelShortcut = manifest.PanelShortcut ?? string.Empty;
        Navigation = manifest.Navigation?.ToList() ?? new List<PluginNavItem>();
        WidgetSlots = manifest.WidgetSlots?.ToList() ?? new List<string>();
        Commands = manifest.Commands?.ToList() ?? new List<PluginCommand>();
        Settings = manifest.Settings?.ToList() ?? new List<PluginSetting>();
        Permissions = manifest.Permissions.ToList();
        PermissionsText = Permissions.Count == 0
            ? "No permissions requested"
            : string.Join(", ", Permissions.Select(PluginPermissionCatalog.GetLabel));
        InstallSource = installSource;
        InstallSourceLabel = installSource switch
        {
            PluginInstallSourceType.Github => "GitHub",
            PluginInstallSourceType.Url => "URL",
            PluginInstallSourceType.Npm => "NPM",
            _ => "Built-in"
        };
        IsEnabled = isEnabled;
    }

    public string Id { get; }
    public string Name { get; }
    public string Version { get; }
    public string Description { get; }
    public string Author { get; }
    public string Homepage { get; }
    public string Icon { get; }
    public string IconTooltip { get; }
    public int IconOrder { get; }
    public PluginType Type { get; }
    public string TypeLabel { get; }
    public string Component { get; }
    public string PanelTitle { get; }
    public string PanelSize { get; }
    public string PanelPosition { get; }
    public bool PanelAllowMultiple { get; }
    public bool PanelClosable { get; }
    public string PanelShortcut { get; }
    public IReadOnlyList<PluginNavItem> Navigation { get; }
    public IReadOnlyList<string> WidgetSlots { get; }
    public IReadOnlyList<PluginCommand> Commands { get; }
    public IReadOnlyList<PluginSetting> Settings { get; }
    public IReadOnlyList<PluginPermission> Permissions { get; }
    public string PermissionsText { get; }
    public PluginInstallSourceType InstallSource { get; }
    public string InstallSourceLabel { get; }
    public int CommandsCount => Commands.Count;
    public int SettingsCount => Settings.Count;
    public int NavigationCount => Navigation.Count;
    public int WidgetSlotCount => WidgetSlots.Count;
    public bool HasPermissions => Permissions.Count > 0;
    public bool IsApp => Type == PluginType.App;
    public bool IsPanel => Type == PluginType.Panel;
    public bool IsWidget => Type == PluginType.Widget;
    public bool IsService => Type == PluginType.Service;
    public bool IsBuiltin => InstallSource == PluginInstallSourceType.Builtin;
    public bool IsRemovable => !IsBuiltin;
    public string PanelSizeClass => $"size-{PanelSize}";
    public string PanelPositionClass => $"position-{PanelPosition}";

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private bool _isActive;
}
