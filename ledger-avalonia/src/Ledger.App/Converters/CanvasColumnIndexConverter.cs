using Avalonia.Data.Converters;
using Ledger.Core;
using System;
using System.Globalization;
using System.Linq;

namespace Ledger.App.Converters;

public sealed class CanvasColumnIndexConverter : IValueConverter
{
    public static CanvasColumnIndexConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CanvasConfig canvas || parameter is not string columnId)
        {
            return 0;
        }

        var index = canvas.Columns.ToList().FindIndex(c => string.Equals(c.Id, columnId, StringComparison.OrdinalIgnoreCase));
        return index >= 0 ? index : 0;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
