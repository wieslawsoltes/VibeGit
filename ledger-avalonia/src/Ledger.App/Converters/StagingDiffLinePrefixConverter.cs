using Avalonia.Data.Converters;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class StagingDiffLinePrefixConverter : IValueConverter
{
    public static StagingDiffLinePrefixConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            StagingDiffLineType.Add => "+",
            StagingDiffLineType.Delete => "-",
            _ => " "
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
