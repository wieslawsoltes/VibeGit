using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class DiscardFileConfirmMenuTextConverter : IMultiValueConverter
{
    public static DiscardFileConfirmMenuTextConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2)
        {
            return "Discard Changes";
        }

        var filePath = values[0]?.ToString();
        var confirmPath = values[1]?.ToString();

        if (!string.IsNullOrWhiteSpace(filePath) &&
            string.Equals(filePath, confirmPath, StringComparison.Ordinal))
        {
            return "Confirm Discard";
        }

        return "Discard Changes";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
