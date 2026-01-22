using Avalonia.Data.Converters;
using System;
using System.Globalization;
using System.IO;

namespace Ledger.App.Converters;

/// <summary>
/// Converts a full path to just the folder/file name
/// </summary>
public sealed class PathToNameConverter : IValueConverter
{
    public static PathToNameConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string path && !string.IsNullOrEmpty(path))
        {
            return Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }
        return "—";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
