using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

/// <summary>
/// Converts a full hash to a short 7-character hash
/// </summary>
public sealed class ShortHashConverter : IValueConverter
{
    public static ShortHashConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string hash && !string.IsNullOrEmpty(hash))
        {
            return hash.Length >= 7 ? hash[..7] : hash;
        }
        return "—";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
