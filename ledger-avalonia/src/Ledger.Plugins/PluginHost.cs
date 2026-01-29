using Ledger.Core;
using Ledger.Infrastructure;
using Microsoft.Extensions.Logging;

namespace Ledger.Plugins;

public sealed class PluginHost
{
    private readonly Dictionary<string, IPlugin> _plugins = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, HashSet<PluginPermission>> _grantedPermissions = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<PluginHost> _logger;
    private readonly EventBus _eventBus;

    public PluginHost(ILogger<PluginHost> logger, EventBus eventBus)
    {
        _logger = logger;
        _eventBus = eventBus;
    }

    public void Register(IPlugin plugin)
    {
        _plugins[plugin.Manifest.Id] = plugin;
        _logger.LogInformation("Registered plugin {PluginId}", plugin.Manifest.Id);
    }

    public void Unregister(string pluginId)
    {
        if (_plugins.Remove(pluginId))
        {
            _grantedPermissions.Remove(pluginId);
            _logger.LogInformation("Unregistered plugin {PluginId}", pluginId);
        }
    }

    public IReadOnlyList<PluginManifest> List()
    {
        return _plugins.Values.Select(p => p.Manifest).ToList();
    }

    public async Task<OperationResult> ActivateAsync(
        string pluginId,
        IEnumerable<PluginPermission> grantedPermissions,
        CancellationToken cancellationToken = default)
    {
        if (!_plugins.TryGetValue(pluginId, out var plugin))
        {
            return OperationResult.Fail("Plugin not found.");
        }

        _grantedPermissions[pluginId] = new HashSet<PluginPermission>(grantedPermissions);
        var context = BuildContext(plugin);

        await plugin.ActivateAsync(context, cancellationToken);
        _logger.LogInformation("Activated plugin {PluginId}", pluginId);
        return OperationResult.Ok("Plugin activated.");
    }

    public async Task<OperationResult> DeactivateAsync(string pluginId, CancellationToken cancellationToken = default)
    {
        if (!_plugins.TryGetValue(pluginId, out var plugin))
        {
            return OperationResult.Fail("Plugin not found.");
        }

        await plugin.DeactivateAsync(cancellationToken);
        _logger.LogInformation("Deactivated plugin {PluginId}", pluginId);
        return OperationResult.Ok("Plugin deactivated.");
    }

    private PluginContext BuildContext(IPlugin plugin)
    {
        var permissions = _grantedPermissions.TryGetValue(plugin.Manifest.Id, out var granted)
            ? granted
            : new HashSet<PluginPermission>();

        var logger = new PluginLogger(_logger, plugin.Manifest.Id);
        var storage = new InMemoryPluginStorage();
        var api = new PluginApi(permissions, _eventBus);

        return new PluginContext(logger, storage, api);
    }

    private sealed class PluginLogger : IPluginLogger
    {
        private readonly ILogger _logger;
        private readonly string _pluginId;

        public PluginLogger(ILogger logger, string pluginId)
        {
            _logger = logger;
            _pluginId = pluginId;
        }

        public void Info(string message) => _logger.LogInformation("[{Plugin}] {Message}", _pluginId, message);
        public void Warn(string message) => _logger.LogWarning("[{Plugin}] {Message}", _pluginId, message);
        public void Error(string message) => _logger.LogError("[{Plugin}] {Message}", _pluginId, message);
    }

    private sealed class InMemoryPluginStorage : IPluginStorage
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

        public Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
        {
            _values[key] = value;
            return Task.CompletedTask;
        }

        public Task<string?> GetAsync(string key, CancellationToken cancellationToken = default)
        {
            _values.TryGetValue(key, out var value);
            return Task.FromResult<string?>(value);
        }

        public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            _values.Remove(key);
            return Task.CompletedTask;
        }
    }

    private sealed class PluginApi : IPluginApi
    {
        private readonly HashSet<PluginPermission> _permissions;
        private readonly EventBus _eventBus;

        public PluginApi(HashSet<PluginPermission> permissions, EventBus eventBus)
        {
            _permissions = permissions;
            _eventBus = eventBus;
        }

        public Task RefreshAsync(CancellationToken cancellationToken = default)
        {
            if (!_permissions.Contains(PluginPermission.GitRead))
            {
                throw new InvalidOperationException("Missing git:read permission.");
            }

            _eventBus.Publish(new RepoSwitchedEvent(null, "refresh", DateTimeOffset.Now));
            return Task.CompletedTask;
        }

        public Task ShowNotificationAsync(string message, CancellationToken cancellationToken = default)
        {
            if (!_permissions.Contains(PluginPermission.Notifications))
            {
                throw new InvalidOperationException("Missing notifications permission.");
            }

            _eventBus.Publish(new GitStashEvent(message, DateTimeOffset.Now));
            return Task.CompletedTask;
        }
    }
}
