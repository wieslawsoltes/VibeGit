using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Ledger.Core;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class PluginTypeEnabledToBrushConverter : IMultiValueConverter
{
    public static PluginTypeEnabledToBrushConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2 || values[1] is not bool isEnabled || !isEnabled)
        {
            return GetMutedBrush();
        }

        if (values[0] is PluginType type)
        {
            var brush = PluginTypeToBrushConverter.Instance.Convert(type, typeof(IBrush), null, culture);
            if (brush is IBrush result)
            {
                return result;
            }
        }

        return GetMutedBrush();
    }

    public object? ConvertBack(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static IBrush GetMutedBrush()
    {
        if (Application.Current?.Resources.TryGetValue("TextSecondaryBrush", out var brush) == true
            && brush is IBrush result)
        {
            return result;
        }

        return Brushes.Gray;
    }
}
