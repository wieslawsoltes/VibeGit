using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class ObjectNullConverter : IValueConverter
{
    public static ObjectNullConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}