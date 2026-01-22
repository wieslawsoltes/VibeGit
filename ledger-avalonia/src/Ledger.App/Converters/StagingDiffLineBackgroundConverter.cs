using Avalonia.Data.Converters;
using Avalonia.Media;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class StagingDiffLineBackgroundConverter : IValueConverter
{
    public static StagingDiffLineBackgroundConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            StagingDiffLineType.Add => Brush.Parse("#E6F6E6"),
            StagingDiffLineType.Delete => Brush.Parse("#FFEBE9"),
            _ => Brushes.Transparent
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
