using Avalonia.Data.Converters;
using Ledger.Core;
using System;
using System.Globalization;
using System.Linq;

namespace Ledger.App.Converters;

public sealed class CanvasColumnMinWidthConverter : IValueConverter
{
    public static CanvasColumnMinWidthConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CanvasConfig canvas || parameter is not string columnId)
        {
            return 0d;
        }

        var column = canvas.Columns.FirstOrDefault(c => string.Equals(c.Id, columnId, StringComparison.OrdinalIgnoreCase));
        if (column?.MinWidth is null)
        {
            return 0d;
        }

        return column.MinWidth.Value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
