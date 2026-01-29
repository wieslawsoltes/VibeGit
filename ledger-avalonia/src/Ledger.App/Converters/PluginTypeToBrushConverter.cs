using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class PluginTypeToBrushConverter : IValueConverter
{
    public static PluginTypeToBrushConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not PluginType type)
        {
            return Brushes.Transparent;
        }

        var key = type switch
        {
            PluginType.App => "PluginAppBrush",
            PluginType.Panel => "PluginPanelBrush",
            PluginType.Widget => "PluginWidgetBrush",
            PluginType.Service => "PluginServiceBrush",
            _ => "AccentBrush"
        };

        if (Application.Current?.Resources.TryGetValue(key, out var brush) == true && brush is IBrush result)
        {
            return result;
        }

        return type switch
        {
            PluginType.App => Brush.Parse("#7DD3FC"),
            PluginType.Panel => Brush.Parse("#FBBF24"),
            PluginType.Widget => Brush.Parse("#34D399"),
            PluginType.Service => Brush.Parse("#A78BFA"),
            _ => Brush.Parse("#5B9BD5")
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
