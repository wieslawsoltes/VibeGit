using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Ledger.App.Converters;

public class BoolToDiscardTextConverter : IValueConverter
{
    public static readonly BoolToDiscardTextConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isConfirm && isConfirm)
        {
            return "Confirm?";
        }
        return "✕ Discard All";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
