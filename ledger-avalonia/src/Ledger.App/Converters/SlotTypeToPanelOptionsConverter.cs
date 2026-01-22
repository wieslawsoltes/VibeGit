using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class SlotTypeToPanelOptionsConverter : IValueConverter
{
    public static SlotTypeToPanelOptionsConverter Instance { get; } = new();

    private static readonly IReadOnlyList<string> ListPanels = new[]
    {
        "pr-list",
        "branch-list",
        "remote-list",
        "worktree-list",
        "stash-list",
        "commit-list",
        "repo-list",
        "sidebar"
    };

    private static readonly IReadOnlyList<string> VizPanels = new[]
    {
        "git-graph",
        "timeline",
        "tech-tree"
    };

    private static readonly IReadOnlyList<string> EditorPanels = new[]
    {
        "editor"
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var slot = value?.ToString()?.ToLowerInvariant();
        return slot switch
        {
            "viz" => VizPanels,
            "editor" => EditorPanels,
            _ => ListPanels
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
