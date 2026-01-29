using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class PluginIconConverter : IValueConverter
{
    public static PluginIconConverter Instance { get; } = new();

    private static readonly IReadOnlyDictionary<string, Geometry> IconMap = BuildIconMap();
    private static readonly Geometry FallbackIcon = IconMap["puzzle"];

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null)
        {
            return FallbackIcon;
        }

        var key = value.ToString();
        if (string.IsNullOrWhiteSpace(key))
        {
            return FallbackIcon;
        }

        if (IconMap.TryGetValue(key, out var icon))
        {
            return icon;
        }

        return FallbackIcon;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static IReadOnlyDictionary<string, Geometry> BuildIconMap()
    {
        var map = new Dictionary<string, Geometry>(StringComparer.OrdinalIgnoreCase)
        {
            ["users"] = Geometry.Parse("M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2 M16 3.128a4 4 0 0 1 0 7.744 M22 21v-2a4 4 0 0 0-3-3.87 M13.0 7.0 A4.0 4.0 0 1 0 5.0 7.0 A4.0 4.0 0 1 0 13.0 7.0"),
            ["layout-dashboard"] = Geometry.Parse("M4.0 3.0 H9.0 A1.0 1.0 0 0 1 10.0 4.0 V11.0 A1.0 1.0 0 0 1 9.0 12.0 H4.0 A1.0 1.0 0 0 1 3.0 11.0 V4.0 A1.0 1.0 0 0 1 4.0 3.0 Z M15.0 3.0 H20.0 A1.0 1.0 0 0 1 21.0 4.0 V7.0 A1.0 1.0 0 0 1 20.0 8.0 H15.0 A1.0 1.0 0 0 1 14.0 7.0 V4.0 A1.0 1.0 0 0 1 15.0 3.0 Z M15.0 12.0 H20.0 A1.0 1.0 0 0 1 21.0 13.0 V20.0 A1.0 1.0 0 0 1 20.0 21.0 H15.0 A1.0 1.0 0 0 1 14.0 20.0 V13.0 A1.0 1.0 0 0 1 15.0 12.0 Z M4.0 16.0 H9.0 A1.0 1.0 0 0 1 10.0 17.0 V20.0 A1.0 1.0 0 0 1 9.0 21.0 H4.0 A1.0 1.0 0 0 1 3.0 20.0 V17.0 A1.0 1.0 0 0 1 4.0 16.0 Z"),
            ["activity"] = Geometry.Parse("M22 12h-2.48a2 2 0 0 0-1.93 1.46l-2.35 8.36a.25.25 0 0 1-.48 0L9.24 2.18a.25.25 0 0 0-.48 0l-2.35 8.36A2 2 0 0 1 4.49 12H2"),
            ["git-pull-request"] = Geometry.Parse("M21.0 18.0 A3.0 3.0 0 1 0 15.0 18.0 A3.0 3.0 0 1 0 21.0 18.0 M9.0 6.0 A3.0 3.0 0 1 0 3.0 6.0 A3.0 3.0 0 1 0 9.0 6.0 M13 6h3a2 2 0 0 1 2 2v7 M6.0 9.0 L6.0 21.0"),
            ["git-branch"] = Geometry.Parse("M6.0 3.0 L6.0 15.0 M21.0 6.0 A3.0 3.0 0 1 0 15.0 6.0 A3.0 3.0 0 1 0 21.0 6.0 M9.0 18.0 A3.0 3.0 0 1 0 3.0 18.0 A3.0 3.0 0 1 0 9.0 18.0 M18 9a9 9 0 0 1-9 9"),
            ["sparkles"] = Geometry.Parse("M11.017 2.814a1 1 0 0 1 1.966 0l1.051 5.558a2 2 0 0 0 1.594 1.594l5.558 1.051a1 1 0 0 1 0 1.966l-5.558 1.051a2 2 0 0 0-1.594 1.594l-1.051 5.558a1 1 0 0 1-1.966 0l-1.051-5.558a2 2 0 0 0-1.594-1.594l-5.558-1.051a1 1 0 0 1 0-1.966l5.558-1.051a2 2 0 0 0 1.594-1.594z M20 2v4 M22 4h-4 M6.0 20.0 A2.0 2.0 0 1 0 2.0 20.0 A2.0 2.0 0 1 0 6.0 20.0"),
            ["git-commit-vertical"] = Geometry.Parse("M12 3v6 M15.0 12.0 A3.0 3.0 0 1 0 9.0 12.0 A3.0 3.0 0 1 0 15.0 12.0 M12 15v6"),
            ["chart-bar"] = Geometry.Parse("M3 3v16a2 2 0 0 0 2 2h16 M7 16h8 M7 11h12 M7 6h3"),
            ["inbox"] = Geometry.Parse("M22.0 12.0 L16.0 12.0 L14.0 15.0 L10.0 15.0 L8.0 12.0 L2.0 12.0 M5.45 5.11 2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z"),
            ["bot"] = Geometry.Parse("M12 8V4H8 M6.0 8.0 H18.0 A2.0 2.0 0 0 1 20.0 10.0 V18.0 A2.0 2.0 0 0 1 18.0 20.0 H6.0 A2.0 2.0 0 0 1 4.0 18.0 V10.0 A2.0 2.0 0 0 1 6.0 8.0 Z M2 14h2 M20 14h2 M15 13v2 M9 13v2"),
            ["settings"] = Geometry.Parse("M9.671 4.136a2.34 2.34 0 0 1 4.659 0 2.34 2.34 0 0 0 3.319 1.915 2.34 2.34 0 0 1 2.33 4.033 2.34 2.34 0 0 0 0 3.831 2.34 2.34 0 0 1-2.33 4.033 2.34 2.34 0 0 0-3.319 1.915 2.34 2.34 0 0 1-4.659 0 2.34 2.34 0 0 0-3.32-1.915 2.34 2.34 0 0 1-2.33-4.033 2.34 2.34 0 0 0 0-3.831A2.34 2.34 0 0 1 6.35 6.051a2.34 2.34 0 0 0 3.319-1.915 M15.0 12.0 A3.0 3.0 0 1 0 9.0 12.0 A3.0 3.0 0 1 0 15.0 12.0"),
            ["settings-2"] = Geometry.Parse("M14 17H5 M19 7h-9 M20.0 17.0 A3.0 3.0 0 1 0 14.0 17.0 A3.0 3.0 0 1 0 20.0 17.0 M10.0 7.0 A3.0 3.0 0 1 0 4.0 7.0 A3.0 3.0 0 1 0 10.0 7.0"),
            ["folder-git-2"] = Geometry.Parse("M18 19a5 5 0 0 1-5-5v8 M9 20H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h3.9a2 2 0 0 1 1.69.9l.81 1.2a2 2 0 0 0 1.67.9H20a2 2 0 0 1 2 2v5 M15.0 12.0 A2.0 2.0 0 1 0 11.0 12.0 A2.0 2.0 0 1 0 15.0 12.0 M22.0 19.0 A2.0 2.0 0 1 0 18.0 19.0 A2.0 2.0 0 1 0 22.0 19.0"),
            ["folder"] = Geometry.Parse("M20 20a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.9a2 2 0 0 1-1.69-.9L9.6 3.9A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13a2 2 0 0 0 2 2Z"),
            ["message-square"] = Geometry.Parse("M22 17a2 2 0 0 1-2 2H6.828a2 2 0 0 0-1.414.586l-2.202 2.202A.71.71 0 0 1 2 21.286V5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2z"),
            ["clipboard-list"] = Geometry.Parse("M9.0 2.0 H15.0 A1.0 1.0 0 0 1 16.0 3.0 V5.0 A1.0 1.0 0 0 1 15.0 6.0 H9.0 A1.0 1.0 0 0 1 8.0 5.0 V3.0 A1.0 1.0 0 0 1 9.0 2.0 Z M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2 M12 11h4 M12 16h4 M8 11h.01 M8 16h.01"),
            ["file-text"] = Geometry.Parse("M6 22a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h8a2.4 2.4 0 0 1 1.704.706l3.588 3.588A2.4 2.4 0 0 1 20 8v12a2 2 0 0 1-2 2z M14 2v5a1 1 0 0 0 1 1h5 M10 9H8 M16 13H8 M16 17H8"),
            ["zap"] = Geometry.Parse("M4 14a1 1 0 0 1-.78-1.63l9.9-10.2a.5.5 0 0 1 .86.46l-1.92 6.02A1 1 0 0 0 13 10h7a1 1 0 0 1 .78 1.63l-9.9 10.2a.5.5 0 0 1-.86-.46l1.92-6.02A1 1 0 0 0 11 14z"),
            ["file-code"] = Geometry.Parse("M6 22a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h8a2.4 2.4 0 0 1 1.704.706l3.588 3.588A2.4 2.4 0 0 1 20 8v12a2 2 0 0 1-2 2z M14 2v5a1 1 0 0 0 1 1h5 M10 12.5 8 15l2 2.5 m14 12.5 2 2.5-2 2.5"),
            ["layers"] = Geometry.Parse("M12.83 2.18a2 2 0 0 0-1.66 0L2.6 6.08a1 1 0 0 0 0 1.83l8.58 3.91a2 2 0 0 0 1.66 0l8.58-3.9a1 1 0 0 0 0-1.83z M2 12a1 1 0 0 0 .58.91l8.6 3.91a2 2 0 0 0 1.65 0l8.58-3.9A1 1 0 0 0 22 12 M2 17a1 1 0 0 0 .58.91l8.6 3.91a2 2 0 0 0 1.65 0l8.58-3.9A1 1 0 0 0 22 17"),
            ["terminal"] = Geometry.Parse("M12 19h8 m4 17 6-6-6-6"),
            ["wand"] = Geometry.Parse("M15 4V2 M15 16v-2 M8 9h2 M20 9h2 M17.8 11.8 19 13 M15 9h.01 M17.8 6.2 19 5 m3 21 9-9 M12.2 6.2 11 5"),
            ["brain"] = Geometry.Parse("M12 18V5 M15 13a4.17 4.17 0 0 1-3-4 4.17 4.17 0 0 1-3 4 M17.598 6.5A3 3 0 1 0 12 5a3 3 0 1 0-5.598 1.5 M17.997 5.125a4 4 0 0 1 2.526 5.77 M18 18a4 4 0 0 0 2-7.464 M19.967 17.483A4 4 0 1 1 12 18a4 4 0 1 1-7.967-.517 M6 18a4 4 0 0 1-2-7.464 M6.003 5.125a4 4 0 0 0-2.526 5.77"),
            ["code"] = Geometry.Parse("m16 18 6-6-6-6 m8 6-6 6 6 6"),
            ["database"] = Geometry.Parse("M3 5V19A9 3 0 0 0 21 19V5 M3 12A9 3 0 0 0 21 12"),
            ["globe"] = Geometry.Parse("M22.0 12.0 A10.0 10.0 0 1 0 2.0 12.0 A10.0 10.0 0 1 0 22.0 12.0 M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20 M2 12h20"),
            ["lock"] = Geometry.Parse("M5.0 11.0 H19.0 A2.0 2.0 0 0 1 21.0 13.0 V20.0 A2.0 2.0 0 0 1 19.0 22.0 H5.0 A2.0 2.0 0 0 1 3.0 20.0 V13.0 A2.0 2.0 0 0 1 5.0 11.0 Z M7 11V7a5 5 0 0 1 10 0v4"),
            ["search"] = Geometry.Parse("m21 21-4.34-4.34 M19.0 11.0 A8.0 8.0 0 1 0 3.0 11.0 A8.0 8.0 0 1 0 19.0 11.0"),
            ["shield"] = Geometry.Parse("M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z"),
            ["puzzle"] = Geometry.Parse("M15.39 4.39a1 1 0 0 0 1.68-.474 2.5 2.5 0 1 1 3.014 3.015 1 1 0 0 0-.474 1.68l1.683 1.682a2.414 2.414 0 0 1 0 3.414L19.61 15.39a1 1 0 0 1-1.68-.474 2.5 2.5 0 1 0-3.014 3.015 1 1 0 0 1 .474 1.68l-1.683 1.682a2.414 2.414 0 0 1-3.414 0L8.61 19.61a1 1 0 0 0-1.68.474 2.5 2.5 0 1 1-3.014-3.015 1 1 0 0 0 .474-1.68l-1.683-1.682a2.414 2.414 0 0 1 0-3.414L4.39 8.61a1 1 0 0 1 1.68.474 2.5 2.5 0 1 0 3.014-3.015 1 1 0 0 1-.474-1.68l1.683-1.682a2.414 2.414 0 0 1 3.414 0z"),
            ["house"] = Geometry.Parse("M15 21v-8a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v8 M3 10a2 2 0 0 1 .709-1.528l7-6a2 2 0 0 1 2.582 0l7 6A2 2 0 0 1 21 10v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z")
        };

        map["bar-chart"] = map["chart-bar"];
        map["git-commit"] = map["git-commit-vertical"];
        map["message"] = map["message-square"];
        map["home"] = map["house"];
        map["wand-2"] = map["wand"];
        map["code-2"] = map["code"];

        return map;
    }
}
