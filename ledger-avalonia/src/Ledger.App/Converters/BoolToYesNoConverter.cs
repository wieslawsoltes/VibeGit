using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

/// <summary>
/// Converts a boolean to "Yes" or "No" string
/// </summary>
public sealed class BoolToYesNoConverter : IValueConverter
{
    public static BoolToYesNoConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool b)
        {
            return b ? "Yes" : "No";
        }
        return "—";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
