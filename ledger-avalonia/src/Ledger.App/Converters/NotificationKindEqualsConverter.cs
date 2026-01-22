using Avalonia.Data.Converters;
using Ledger.App.ViewModels;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

/// <summary>
/// Converts ToastKind to boolean for class conditional
/// </summary>
public sealed class NotificationKindEqualsConverter : IValueConverter
{
    public static NotificationKindEqualsConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not ToastKind kind || parameter is not string kindName)
        {
            return false;
        }

        return kindName.ToLowerInvariant() switch
        {
            "success" => kind == ToastKind.Success,
            "error" => kind == ToastKind.Error,
            "warning" => kind == ToastKind.Warning,
            "info" => kind == ToastKind.Info,
            _ => false
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
