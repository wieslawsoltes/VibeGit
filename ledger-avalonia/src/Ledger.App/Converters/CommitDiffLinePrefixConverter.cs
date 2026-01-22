using Avalonia.Data.Converters;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class CommitDiffLinePrefixConverter : IValueConverter
{
    public static CommitDiffLinePrefixConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            CommitDiffLineType.Add => "+",
            CommitDiffLineType.Delete => "-",
            _ => " "
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
