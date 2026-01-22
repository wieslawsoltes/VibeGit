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

public sealed record PluginManifest(
    string Id,
    string Name,
    string Version,
    PluginType Type,
    IReadOnlyList<PluginPermission> Permissions);

public sealed record PluginCommand(
    string Id,
    string Name,
    string Description);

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
