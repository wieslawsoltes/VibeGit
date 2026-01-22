using Avalonia.Data.Converters;
using Ledger.Core;
using System;
using System.Globalization;
using System.Linq;

namespace Ledger.App.Converters;

public sealed class CanvasColumnWidthConverter : IValueConverter
{
    public static CanvasColumnWidthConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CanvasConfig canvas || parameter is not string columnId)
        {
            return double.NaN;
        }

        var column = canvas.Columns.FirstOrDefault(c => string.Equals(c.Id, columnId, StringComparison.OrdinalIgnoreCase));
        if (column?.Width is null)
        {
            return double.NaN;
        }

        return column.Width.Value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
