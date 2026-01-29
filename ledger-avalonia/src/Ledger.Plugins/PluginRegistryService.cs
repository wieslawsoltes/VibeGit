using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Ledger.Core;
using Microsoft.Extensions.Logging;

namespace Ledger.Plugins;

public sealed class PluginRegistryService
{
    private readonly ISettingsStore _settingsStore;
    private readonly PluginHost _pluginHost;
    private readonly ILogger<PluginRegistryService> _logger;
    private readonly HttpClient _httpClient;
    private readonly HashSet<string> _registered = new(StringComparer.OrdinalIgnoreCase);
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public PluginRegistryService(ISettingsStore settingsStore, PluginHost pluginHost, ILogger<PluginRegistryService> logger)
    {
        _settingsStore = settingsStore;
        _pluginHost = pluginHost;
        _logger = logger;
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
    }

    public async Task RegisterInstalledPluginsAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var installed = settings.InstalledPlugins ?? Array.Empty<InstalledPlugin>();
        foreach (var plugin in installed)
        {
            RegisterPlugin(plugin.Manifest);
        }
    }

    public async Task<OperationResult> InstallAsync(
        PluginInstallSource source,
        CancellationToken cancellationToken = default)
    {
        var manifest = await FetchManifestAsync(source, cancellationToken);
        if (manifest is null)
        {
            return OperationResult.Fail("Failed to fetch plugin manifest.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Id) || string.IsNullOrWhiteSpace(manifest.Name))
        {
            return OperationResult.Fail("Plugin manifest missing required fields.");
        }

        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var installed = settings.InstalledPlugins?.ToList() ?? new List<InstalledPlugin>();

        if (installed.Any(entry => string.Equals(entry.Manifest.Id, manifest.Id, StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult.Fail("Plugin already installed.");
        }

        var entry = new InstalledPlugin(manifest, source, DateTimeOffset.Now, DateTimeOffset.Now);
        installed.Add(entry);

        var updated = settings with { InstalledPlugins = installed };
        await _settingsStore.SaveAsync(updated, cancellationToken);

        RegisterPlugin(manifest);
        return OperationResult.Ok("Plugin installed.");
    }

    public async Task<OperationResult> UninstallAsync(string pluginId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
        {
            return OperationResult.Fail("Plugin id is required.");
        }

        var settings = await _settingsStore.LoadAsync(cancellationToken);
        var installed = settings.InstalledPlugins?.ToList() ?? new List<InstalledPlugin>();
        var entry = installed.FirstOrDefault(plugin => string.Equals(plugin.Manifest.Id, pluginId, StringComparison.OrdinalIgnoreCase));
        if (entry is null)
        {
            return OperationResult.Fail("Plugin is not installed.");
        }

        installed.Remove(entry);
        var updated = settings with { InstalledPlugins = installed };
        await _settingsStore.SaveAsync(updated, cancellationToken);

        await _pluginHost.DeactivateAsync(pluginId, cancellationToken);
        _pluginHost.Unregister(pluginId);
        _registered.Remove(pluginId);

        return OperationResult.Ok("Plugin uninstalled.");
    }

    private void RegisterPlugin(PluginManifest manifest)
    {
        if (_registered.Contains(manifest.Id))
        {
            return;
        }

        _pluginHost.Register(new ManifestOnlyPlugin(manifest));
        _registered.Add(manifest.Id);
    }

    private async Task<PluginManifest?> FetchManifestAsync(
        PluginInstallSource source,
        CancellationToken cancellationToken)
    {
        return source.Type switch
        {
            PluginInstallSourceType.Github => await FetchGitHubManifestAsync(source.Location, cancellationToken),
            PluginInstallSourceType.Url => await FetchUrlManifestAsync(source.Location, cancellationToken),
            PluginInstallSourceType.Npm => await FetchNpmManifestAsync(source.Location, cancellationToken),
            _ => null
        };
    }

    private async Task<PluginManifest?> FetchGitHubManifestAsync(string input, CancellationToken cancellationToken)
    {
        var repo = NormalizeGitHubRepo(input);
        if (repo is null)
        {
            return null;
        }

        var candidates = new[]
        {
            $"https://raw.githubusercontent.com/{repo}/main/ledger-plugin.json",
            $"https://raw.githubusercontent.com/{repo}/master/ledger-plugin.json"
        };

        foreach (var url in candidates)
        {
            var manifest = await FetchUrlManifestAsync(url, cancellationToken);
            if (manifest is not null)
            {
                return manifest;
            }
        }

        return null;
    }

    private async Task<PluginManifest?> FetchUrlManifestAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return ParseManifest(json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch plugin manifest from {Url}", url);
            return null;
        }
    }

    private async Task<PluginManifest?> FetchNpmManifestAsync(string packageName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(packageName))
        {
            return null;
        }

        try
        {
            using var response = await _httpClient.GetAsync($"https://registry.npmjs.org/{packageName}/latest", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("ledgerPlugin", out var pluginElement))
            {
                return ParseManifest(pluginElement.GetRawText());
            }

            if (doc.RootElement.TryGetProperty("ledger", out var ledgerElement) &&
                ledgerElement.TryGetProperty("manifest", out var manifestElement) &&
                manifestElement.ValueKind == JsonValueKind.Object)
            {
                return ParseManifest(manifestElement.GetRawText());
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch NPM manifest for {Package}", packageName);
            return null;
        }
    }

    private PluginManifest? ParseManifest(string json)
    {
        try
        {
            var dto = JsonSerializer.Deserialize<PluginManifestDto>(json, _jsonOptions);
            if (dto is null || string.IsNullOrWhiteSpace(dto.Id) || string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.Version))
            {
                return null;
            }

            var type = ParsePluginType(dto.Type);
            var permissions = ParsePermissions(dto.Permissions);
            var navigation = dto.Navigation?.Select(item => new PluginNavItem(item.Id ?? string.Empty, item.Label ?? string.Empty, item.Icon)).ToList();
            var commands = dto.Commands?.Select(cmd => new PluginCommand(
                cmd.Id ?? string.Empty,
                cmd.Name ?? string.Empty,
                cmd.Description ?? string.Empty,
                cmd.Shortcut)).ToList();
            var settings = dto.Settings?.Select(setting => new PluginSetting(
                setting.Key ?? string.Empty,
                setting.Label ?? string.Empty,
                ParseSettingType(setting.Type),
                setting.Description,
                setting.DefaultValue,
                setting.Required ?? false,
                setting.Options?.Select(option => new PluginSettingOption(option.Label ?? string.Empty, option.Value ?? string.Empty)).ToList(),
                setting.Validation is null
                    ? null
                    : new PluginSettingValidation(setting.Validation.Min, setting.Validation.Max, setting.Validation.Pattern, setting.Validation.Message)))
                .ToList();

            return new PluginManifest(
                dto.Id,
                dto.Name,
                dto.Version,
                type,
                permissions,
                dto.Description,
                dto.Author,
                dto.Homepage,
                dto.Icon,
                dto.IconTooltip,
                dto.IconOrder,
                dto.Component,
                navigation,
                dto.Title,
                dto.Size,
                dto.Position,
                dto.AllowMultiple,
                dto.Closable,
                dto.Shortcut,
                dto.Slots,
                commands,
                settings);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse plugin manifest.");
            return null;
        }
    }

    private static PluginType ParsePluginType(string? type)
    {
        return type?.ToLowerInvariant() switch
        {
            "panel" => PluginType.Panel,
            "widget" => PluginType.Widget,
            "service" => PluginType.Service,
            _ => PluginType.App
        };
    }

    private static IReadOnlyList<PluginPermission> ParsePermissions(IReadOnlyList<string>? permissions)
    {
        if (permissions is null)
        {
            return Array.Empty<PluginPermission>();
        }

        var list = new List<PluginPermission>();
        foreach (var permission in permissions)
        {
            switch (permission.ToLowerInvariant())
            {
                case "git:read":
                    list.Add(PluginPermission.GitRead);
                    break;
                case "git:write":
                    list.Add(PluginPermission.GitWrite);
                    break;
                case "fs:read":
                    list.Add(PluginPermission.FsRead);
                    break;
                case "fs:write":
                    list.Add(PluginPermission.FsWrite);
                    break;
                case "network":
                    list.Add(PluginPermission.Network);
                    break;
                case "shell":
                    list.Add(PluginPermission.Shell);
                    break;
                case "clipboard":
                    list.Add(PluginPermission.Clipboard);
                    break;
                case "notifications":
                    list.Add(PluginPermission.Notifications);
                    break;
            }
        }

        return list;
    }

    private static PluginSettingType ParseSettingType(string? type)
    {
        return type?.ToLowerInvariant() switch
        {
            "number" => PluginSettingType.Number,
            "boolean" => PluginSettingType.Boolean,
            "select" => PluginSettingType.Select,
            "multiselect" => PluginSettingType.MultiSelect,
            "color" => PluginSettingType.Color,
            "file" => PluginSettingType.File,
            _ => PluginSettingType.String
        };
    }

    private static string? NormalizeGitHubRepo(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var trimmed = input.Trim();
        if (trimmed.Contains("github.com", StringComparison.OrdinalIgnoreCase))
        {
            var start = trimmed.IndexOf("github.com", StringComparison.OrdinalIgnoreCase);
            if (start < 0)
            {
                return null;
            }

            var repoPart = trimmed[(start + "github.com".Length)..].Trim('/');
            if (repoPart.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                repoPart = repoPart[..^4];
            }

            return repoPart;
        }

        return trimmed.Contains('/') ? trimmed : null;
    }

    private sealed class ManifestOnlyPlugin : IPlugin
    {
        public ManifestOnlyPlugin(PluginManifest manifest)
        {
            Manifest = manifest;
        }

        public PluginManifest Manifest { get; }

        public Task ActivateAsync(PluginContext context, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task DeactivateAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class PluginManifestDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Version { get; set; }
        public string? Type { get; set; }
        public string? Description { get; set; }
        public string? Author { get; set; }
        public string? Homepage { get; set; }
        public string? Icon { get; set; }
        public string? IconTooltip { get; set; }
        public int? IconOrder { get; set; }
        public string? Component { get; set; }
        public List<string>? Permissions { get; set; }
        public List<PluginNavItemDto>? Navigation { get; set; }
        public string? Title { get; set; }
        public string? Size { get; set; }
        public string? Position { get; set; }
        public bool? AllowMultiple { get; set; }
        public bool? Closable { get; set; }
        public string? Shortcut { get; set; }
        public List<string>? Slots { get; set; }
        public List<PluginCommandDto>? Commands { get; set; }
        public List<PluginSettingDto>? Settings { get; set; }
    }

    private sealed class PluginNavItemDto
    {
        public string? Id { get; set; }
        public string? Label { get; set; }
        public string? Icon { get; set; }
    }

    private sealed class PluginCommandDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Shortcut { get; set; }
    }

    private sealed class PluginSettingDto
    {
        public string? Key { get; set; }
        public string? Label { get; set; }
        public string? Type { get; set; }
        public string? Description { get; set; }

        [JsonPropertyName("default")]
        public string? DefaultValue { get; set; }

        public bool? Required { get; set; }
        public List<PluginSettingOptionDto>? Options { get; set; }
        public PluginSettingValidationDto? Validation { get; set; }
    }

    private sealed class PluginSettingOptionDto
    {
        public string? Label { get; set; }
        public string? Value { get; set; }
    }

    private sealed class PluginSettingValidationDto
    {
        public int? Min { get; set; }
        public int? Max { get; set; }
        public string? Pattern { get; set; }
        public string? Message { get; set; }
    }
}
