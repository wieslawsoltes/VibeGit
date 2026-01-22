using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Ledger.App.Converters;

public class FileStatusToIconConverter : IValueConverter
{
    public static readonly FileStatusToIconConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string status)
        {
            return status.ToLowerInvariant() switch
            {
                "a" or "added" => "+",
                "d" or "deleted" => "−",
                "m" or "modified" => "●",
                "r" or "renamed" => "→",
                "?" or "untracked" => "?",
                _ => "?"
            };
        }
        return "?";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
