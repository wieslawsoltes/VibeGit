using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class GitRefDisplayConverter : IValueConverter
{
    public static GitRefDisplayConverter Instance { get; } = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text)
        {
            return string.Empty;
        }

        var cleaned = text.Replace("HEAD -> ", string.Empty, StringComparison.OrdinalIgnoreCase);
        if (cleaned.StartsWith("origin/", StringComparison.OrdinalIgnoreCase))
        {
            cleaned = cleaned.Substring("origin/".Length);
        }

        return cleaned;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
