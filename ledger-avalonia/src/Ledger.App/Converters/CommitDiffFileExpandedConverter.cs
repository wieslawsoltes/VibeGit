using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class CommitDiffFileExpandedConverter : IMultiValueConverter
{
    public static CommitDiffFileExpandedConverter Instance { get; } = new();

    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2)
        {
            return false;
        }

        var path = values[0] as string;
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        if (values[1] is System.Collections.IEnumerable expanded)
        {
            foreach (var item in expanded)
            {
                if (item is string value && string.Equals(value, path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public object ConvertBack(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
