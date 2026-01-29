namespace Ledger.Core;

public enum PluginType
{
    App,
    Panel,
    Widget,
    Service
}

public enum PluginPermission
{
    GitRead,
    GitWrite,
    FsRead,
    FsWrite,
    Network,
    Shell,
    Clipboard,
    Notifications
}

public enum PluginSettingType
{
    String,
    Number,
    Boolean,
    Select,
    MultiSelect,
    Color,
    File
}

public sealed record PluginSettingOption(string Label, string Value);

public sealed record PluginSettingValidation(
    int? Min = null,
    int? Max = null,
    string? Pattern = null,
    string? Message = null);

public sealed record PluginSetting(
    string Key,
    string Label,
    PluginSettingType Type,
    string? Description = null,
    string? DefaultValue = null,
    bool Required = false,
    IReadOnlyList<PluginSettingOption>? Options = null,
    PluginSettingValidation? Validation = null);

public sealed record PluginNavItem(
    string Id,
    string Label,
    string? Icon = null);

public sealed record PluginManifest(
    string Id,
    string Name,
    string Version,
    PluginType Type,
    IReadOnlyList<PluginPermission> Permissions,
    string? Description = null,
    string? Author = null,
    string? Homepage = null,
    string? Icon = null,
    string? IconTooltip = null,
    int? IconOrder = null,
    string? Component = null,
    IReadOnlyList<PluginNavItem>? Navigation = null,
    string? PanelTitle = null,
    string? PanelSize = null,
    string? PanelPosition = null,
    bool? PanelAllowMultiple = null,
    bool? PanelClosable = null,
    string? PanelShortcut = null,
    IReadOnlyList<string>? WidgetSlots = null,
    IReadOnlyList<PluginCommand>? Commands = null,
    IReadOnlyList<PluginSetting>? Settings = null);

public sealed record PluginCommand(
    string Id,
    string Name,
    string Description,
    string? Shortcut = null);

public interface IPlugin
{
    PluginManifest Manifest { get; }
    Task ActivateAsync(PluginContext context, CancellationToken cancellationToken = default);
    Task DeactivateAsync(CancellationToken cancellationToken = default);
}

public sealed class PluginContext
{
    public PluginContext(IPluginLogger logger, IPluginStorage storage, IPluginApi api)
    {
        Logger = logger;
        Storage = storage;
        Api = api;
    }

    public IPluginLogger Logger { get; }
    public IPluginStorage Storage { get; }
    public IPluginApi Api { get; }
}

public interface IPluginLogger
{
    void Info(string message);
    void Warn(string message);
    void Error(string message);
}

public interface IPluginStorage
{
    Task SetAsync(string key, string value, CancellationToken cancellationToken = default);
    Task<string?> GetAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

public interface IPluginApi
{
    Task RefreshAsync(CancellationToken cancellationToken = default);
    Task ShowNotificationAsync(string message, CancellationToken cancellationToken = default);
}
