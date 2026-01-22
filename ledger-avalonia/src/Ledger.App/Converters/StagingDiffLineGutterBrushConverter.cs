using Avalonia.Data.Converters;
using Avalonia.Media;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class StagingDiffLineGutterBrushConverter : IValueConverter
{
    public static StagingDiffLineGutterBrushConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            StagingDiffLineType.Add => Brush.Parse("#D4EDDA"),
            StagingDiffLineType.Delete => Brush.Parse("#F8D7DA"),
            _ => Brushes.Transparent
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
