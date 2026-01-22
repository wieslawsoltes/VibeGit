using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class AiAuthorToBoolConverter : IValueConverter
{
    public static AiAuthorToBoolConverter Instance { get; } = new();

    private static readonly string[] Tokens =
    {
        "bot",
        "github-actions",
        "dependabot",
        "renovate",
        "copilot",
        "codecov",
        "netlify"
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var author = value?.ToString();
        if (string.IsNullOrWhiteSpace(author))
        {
            return false;
        }

        foreach (var token in Tokens)
        {
            if (author.Contains(token, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
