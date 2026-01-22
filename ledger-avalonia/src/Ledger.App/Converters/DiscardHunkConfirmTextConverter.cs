using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class DiscardHunkConfirmTextConverter : IMultiValueConverter
{
    public static DiscardHunkConfirmTextConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2)
        {
            return "Discard hunk";
        }

        if (values[0] is int hunkIndex &&
            values[1] is int confirmIndex &&
            hunkIndex == confirmIndex)
        {
            return "Confirm?";
        }

        return "Discard hunk";
    }
}
