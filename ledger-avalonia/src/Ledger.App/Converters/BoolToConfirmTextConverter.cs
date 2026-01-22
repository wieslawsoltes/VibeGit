using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class BoolToConfirmTextConverter : IValueConverter
{
    public static BoolToConfirmTextConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isConfirm && isConfirm)
        {
            return "Confirm?";
        }

        return parameter?.ToString() ?? "Confirm";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
