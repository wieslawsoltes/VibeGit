using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace Ledger.App.Services;

public sealed class ThemeService
{
    private static readonly IReadOnlyDictionary<string, string> ThemeFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Claude Desktop"] = "claude-desktop.json",
        ["Claude Desktop Dark"] = "claude-desktop-dark.json",
        ["ChatGPT"] = "chatgpt.json",
        ["Conductor"] = "conductor.json",
        ["OpenCode"] = "opencode.json",
        ["Cursor"] = "cursor-default.json",
        ["Dark+ (Default)"] = "dark-plus.json",
        ["Light+ (Default)"] = "light-plus.json",
        ["One Dark Pro"] = "one-dark-pro.json",
        ["Dracula"] = "dracula.json",
        ["GitHub Dark"] = "github-dark.json",
        ["Night Owl"] = "night-owl.json",
        ["Monokai Pro"] = "monokai-pro.json"
    };

    private readonly Avalonia.Controls.ResourceDictionary _overrides = new();
    private readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public ThemeService()
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        app.Resources.MergedDictionaries.Add(_overrides);
    }

    public async Task ApplyThemeAsync(string preference, CancellationToken cancellationToken = default)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        if (string.Equals(preference, "System", StringComparison.OrdinalIgnoreCase))
        {
            ClearOverrides();
            app.RequestedThemeVariant = ThemeVariant.Default;
            return;
        }

        if (string.Equals(preference, "Light", StringComparison.OrdinalIgnoreCase))
        {
            ClearOverrides();
            app.RequestedThemeVariant = ThemeVariant.Light;
            return;
        }

        if (string.Equals(preference, "Dark", StringComparison.OrdinalIgnoreCase))
        {
            ClearOverrides();
            app.RequestedThemeVariant = ThemeVariant.Dark;
            return;
        }

        if (!ThemeFiles.TryGetValue(preference, out var themeFile))
        {
            ClearOverrides();
            app.RequestedThemeVariant = ThemeVariant.Default;
            return;
        }

        var theme = await LoadThemeAsync(themeFile, cancellationToken);
        if (theme is null)
        {
            ClearOverrides();
            app.RequestedThemeVariant = ThemeVariant.Default;
            return;
        }

        var isDark = string.Equals(theme.Type, "dark", StringComparison.OrdinalIgnoreCase);
        app.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;

        ApplyOverrides(MapTheme(theme, isDark));
    }

    private void ClearOverrides()
    {
        _overrides.Clear();
    }

    private void ApplyOverrides(IReadOnlyDictionary<string, object> resources)
    {
        _overrides.Clear();
        foreach (var (key, value) in resources)
        {
            _overrides[key] = value;
        }
    }

    private async Task<VsCodeTheme?> LoadThemeAsync(string fileName, CancellationToken cancellationToken)
    {
        try
        {
            var uri = new Uri($"avares://Ledger.App/Assets/Themes/{fileName}");
            if (!AssetLoader.Exists(uri))
            {
                return null;
            }

            await using var stream = AssetLoader.Open(uri);
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync(cancellationToken);
            return JsonSerializer.Deserialize<VsCodeTheme>(json, _jsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static IReadOnlyDictionary<string, object> MapTheme(VsCodeTheme theme, bool isDark)
    {
        var defaults = ThemeDefaults.For(isDark);
        var colors = theme.Colors ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var bgPrimary = GetColor(colors, "editor.background", defaults.BgPrimary);
        var bgSecondary = GetColor(colors, "sideBar.background", defaults.BgSecondary);
        var bgTertiary = GetColor(colors, "panel.background", defaults.BgTertiary);
        var bgHover = GetColor(colors, "list.hoverBackground", AdjustColor(bgSecondary, isDark ? 0.08 : -0.04));

        var textPrimary = GetColor(colors, "editor.foreground", defaults.TextPrimary, "foreground");
        var textSecondary = GetColor(colors, "descriptionForeground", defaults.TextSecondary, "sideBar.foreground");
        var textMuted = GetColor(colors, "editorLineNumber.foreground", defaults.TextMuted, "descriptionForeground");

        var accent = GetColor(colors, "button.background", defaults.Accent, "focusBorder");
        var accentDim = GetColor(colors, "button.hoverBackground", AdjustColor(accent, isDark ? -0.1 : 0.1));

        var border = GetColor(colors, "panel.border", defaults.BorderColor, "input.border");
        var borderSubtle = AdjustColor(border, isDark ? -0.12 : 0.08);

        var success = GetColor(colors, "gitDecoration.addedResourceForeground", defaults.Success);
        var warning = GetColor(colors, "gitDecoration.modifiedResourceForeground", defaults.Warning);
        var error = GetColor(colors, "errorForeground", defaults.Error, "gitDecoration.deletedResourceForeground");
        var info = GetColor(colors, "focusBorder", defaults.Info);

        var diffAddBg = GetColor(colors, "diffEditor.insertedTextBackground", WithAlpha(success, 40));
        var diffAddLine = GetColor(colors, "diffEditor.insertedLineBackground", WithAlpha(success, 64));
        var diffRemoveBg = GetColor(colors, "diffEditor.removedTextBackground", WithAlpha(error, 40));
        var diffRemoveLine = GetColor(colors, "diffEditor.removedLineBackground", WithAlpha(error, 64));

        var pluginApp = defaults.PluginApp;
        var pluginPanel = defaults.PluginPanel;
        var pluginWidget = defaults.PluginWidget;
        var pluginService = defaults.PluginService;

        var resources = new Dictionary<string, object>
        {
            ["BgPrimary"] = bgPrimary,
            ["BgSecondary"] = bgSecondary,
            ["BgTertiary"] = bgTertiary,
            ["BgHover"] = bgHover,
            ["TextPrimary"] = textPrimary,
            ["TextSecondary"] = textSecondary,
            ["TextMuted"] = textMuted,
            ["Accent"] = accent,
            ["AccentDim"] = accentDim,
            ["BorderColor"] = border,
            ["BorderSubtle"] = borderSubtle,
            ["Success"] = success,
            ["Warning"] = warning,
            ["Error"] = error,
            ["Info"] = info,
            ["DiffAddBg"] = diffAddBg,
            ["DiffAddLineBg"] = diffAddLine,
            ["DiffRemoveBg"] = diffRemoveBg,
            ["DiffRemoveLineBg"] = diffRemoveLine,
            ["PluginApp"] = pluginApp,
            ["PluginPanel"] = pluginPanel,
            ["PluginWidget"] = pluginWidget,
            ["PluginService"] = pluginService,
            ["SuccessBgBrush"] = new SolidColorBrush(WithAlpha(success, 26)),
            ["ErrorBgBrush"] = new SolidColorBrush(WithAlpha(error, 26)),
            ["InfoBgBrush"] = new SolidColorBrush(WithAlpha(info, 26)),
            ["WarningBgBrush"] = new SolidColorBrush(WithAlpha(warning, 26))
        };

        return resources;
    }

    private static Color GetColor(
        IReadOnlyDictionary<string, string> colors,
        string key,
        Color fallback,
        string? secondaryKey = null)
    {
        if (colors.TryGetValue(key, out var value))
        {
            return ParseColor(value, fallback);
        }

        if (!string.IsNullOrWhiteSpace(secondaryKey) && colors.TryGetValue(secondaryKey, out var secondary))
        {
            return ParseColor(secondary, fallback);
        }

        return fallback;
    }

    private static Color ParseColor(string? value, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        var trimmed = value.Trim();
        if (trimmed.StartsWith("#", StringComparison.Ordinal) && trimmed.Length == 9)
        {
            var rrggbbaa = trimmed[1..];
            var converted = $"#{rrggbbaa[^2..]}{rrggbbaa[..6]}";
            if (Color.TryParse(converted, out var withAlpha))
            {
                return withAlpha;
            }
        }

        return Color.TryParse(trimmed, out var parsed) ? parsed : fallback;
    }

    private static Color AdjustColor(Color color, double amount)
    {
        var factor = Math.Clamp(amount, -1, 1);
        byte Adjust(byte channel)
        {
            var value = factor >= 0
                ? channel + (255 - channel) * factor
                : channel * (1 + factor);
            return (byte)Math.Clamp(value, 0, 255);
        }

        return Color.FromArgb(color.A, Adjust(color.R), Adjust(color.G), Adjust(color.B));
    }

    private static Color WithAlpha(Color color, byte alpha)
    {
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    private sealed class VsCodeTheme
    {
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = "dark";
        public Dictionary<string, string> Colors { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed record ThemeDefaults(
        Color BgPrimary,
        Color BgSecondary,
        Color BgTertiary,
        Color TextPrimary,
        Color TextSecondary,
        Color TextMuted,
        Color Accent,
        Color BorderColor,
        Color Success,
        Color Warning,
        Color Error,
        Color Info,
        Color PluginApp,
        Color PluginPanel,
        Color PluginWidget,
        Color PluginService)
    {
        public static ThemeDefaults For(bool isDark)
        {
            return isDark
                ? new ThemeDefaults(
                    Color.Parse("#1E1E1E"),
                    Color.Parse("#252526"),
                    Color.Parse("#2D2D2D"),
                    Color.Parse("#E0E0E0"),
                    Color.Parse("#A0A0A0"),
                    Color.Parse("#707070"),
                    Color.Parse("#569CD6"),
                    Color.Parse("#404040"),
                    Color.Parse("#6A9955"),
                    Color.Parse("#DDB76F"),
                    Color.Parse("#F14C4C"),
                    Color.Parse("#6CB6FF"),
                    Color.Parse("#60B6E6"),
                    Color.Parse("#E7A93C"),
                    Color.Parse("#3FBF8B"),
                    Color.Parse("#9B7FE6"))
                : new ThemeDefaults(
                    Color.Parse("#FFFFFF"),
                    Color.Parse("#F5F5F5"),
                    Color.Parse("#EDEDED"),
                    Color.Parse("#000000"),
                    Color.Parse("#666666"),
                    Color.Parse("#999999"),
                    Color.Parse("#5B9BD5"),
                    Color.Parse("#CCCCCC"),
                    Color.Parse("#4A8C50"),
                    Color.Parse("#C08030"),
                    Color.Parse("#C5060B"),
                    Color.Parse("#0066FF"),
                    Color.Parse("#7DD3FC"),
                    Color.Parse("#FBBF24"),
                    Color.Parse("#34D399"),
                    Color.Parse("#A78BFA"));
        }
    }
}
