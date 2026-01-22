using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class GitRefBadgeBrushConverter : IValueConverter
{
    public static GitRefBadgeBrushConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text)
        {
            return Brushes.Gray;
        }

        if (text.Contains("HEAD", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.Parse("#5B9BD5"));
        }

        if (text.StartsWith("tag:", StringComparison.OrdinalIgnoreCase))
        {
            return new SolidColorBrush(Color.Parse("#C08030"));
        }

        return new SolidColorBrush(Color.Parse("#569CD6"));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
