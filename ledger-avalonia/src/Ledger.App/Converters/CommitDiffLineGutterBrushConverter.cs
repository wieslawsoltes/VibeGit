using Avalonia.Data.Converters;
using Avalonia.Media;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class CommitDiffLineGutterBrushConverter : IValueConverter
{
    public static CommitDiffLineGutterBrushConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            CommitDiffLineType.Add => Brush.Parse("#D4EDDA"),
            CommitDiffLineType.Delete => Brush.Parse("#F8D7DA"),
            _ => Brushes.Transparent
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
