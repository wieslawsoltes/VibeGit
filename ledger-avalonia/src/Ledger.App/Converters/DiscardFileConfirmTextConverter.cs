using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class DiscardFileConfirmTextConverter : IMultiValueConverter
{
    public static DiscardFileConfirmTextConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2)
        {
            return "x";
        }

        var filePath = values[0]?.ToString();
        var confirmPath = values[1]?.ToString();

        if (!string.IsNullOrWhiteSpace(filePath) &&
            string.Equals(filePath, confirmPath, StringComparison.Ordinal))
        {
            return "!";
        }

        return "x";
    }
}
