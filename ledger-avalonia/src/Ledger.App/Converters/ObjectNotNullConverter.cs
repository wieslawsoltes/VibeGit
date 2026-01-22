using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class ObjectNotNullConverter : IValueConverter
{
    public static ObjectNotNullConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is not null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
