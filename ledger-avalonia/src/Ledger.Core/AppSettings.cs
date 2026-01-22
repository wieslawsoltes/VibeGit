using System.Collections.Generic;

namespace Ledger.Core;

public sealed record AppSettings
{
    public string? LastRepoPath { get; init; }
    public IReadOnlyList<string>? RecentRepos { get; init; }
    public IReadOnlyList<string>? OpenRepos { get; init; }
    public string? ThemePreference { get; init; }
    public IReadOnlyList<string>? EnabledPlugins { get; init; }
    public string? ActiveCanvasId { get; init; }
    public IReadOnlyList<CanvasConfig>? Canvases { get; init; }
    public IReadOnlyDictionary<string, GraphColumnSettings>? GraphColumnSettingsByRepo { get; init; }
}
