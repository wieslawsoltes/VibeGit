using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Ledger.App.Converters;

public sealed class BooleanNegationConverter : IValueConverter
{
    public static readonly BooleanNegationConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool boolean ? !boolean : true;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool boolean ? !boolean : false;
    }
}
