using Avalonia.Data.Converters;
using Ledger.Core;
using System;
using System.Globalization;
using System.Linq;

namespace Ledger.App.Converters;

public sealed class CanvasColumnVisibilityConverter : IValueConverter
{
    public static CanvasColumnVisibilityConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CanvasConfig canvas || parameter is not string columnId)
        {
            return true;
        }

        var column = canvas.Columns.FirstOrDefault(c => string.Equals(c.Id, columnId, StringComparison.OrdinalIgnoreCase));
        if (column is null)
        {
            return true;
        }

        return column.Visible ?? true;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
