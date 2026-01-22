using Avalonia.Data.Converters;
using System;
using System.Collections;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class CountToHeightConverter : IValueConverter
{
    public static CountToHeightConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var multiplier = 36d;
        if (parameter is string text && double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
        {
            multiplier = parsed;
        }

        var count = value switch
        {
            int number => number,
            ICollection collection => collection.Count,
            _ => 0
        };

        return Math.Max(0, count * multiplier);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
