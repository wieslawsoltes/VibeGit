using Avalonia.Data.Converters;
using System;
using System.Globalization;
using System.IO;

namespace Ledger.App.Converters;

public sealed class RepoPathDisplayConverter : IValueConverter
{
    public static RepoPathDisplayConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrWhiteSpace(path))
        {
            return "-";
        }

        var trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var parts = trimmed.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length >= 2)
        {
            return $"{parts[^2]}/{parts[^1]}";
        }

        return parts.Length == 1 ? parts[0] : trimmed;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
