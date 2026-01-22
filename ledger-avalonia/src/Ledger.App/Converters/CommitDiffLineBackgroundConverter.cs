using Avalonia.Data.Converters;
using Avalonia.Media;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class CommitDiffLineBackgroundConverter : IValueConverter
{
    public static CommitDiffLineBackgroundConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            CommitDiffLineType.Add => Brush.Parse("#E6F6E6"),
            CommitDiffLineType.Delete => Brush.Parse("#FFEBE9"),
            _ => Brushes.Transparent
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
