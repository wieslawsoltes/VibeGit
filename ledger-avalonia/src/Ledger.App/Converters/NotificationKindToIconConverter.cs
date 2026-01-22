using Avalonia.Data.Converters;
using Ledger.App.ViewModels;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

/// <summary>
/// Converts ToastKind to an icon string like the original app
/// </summary>
public sealed class NotificationKindToIconConverter : IValueConverter
{
    public static NotificationKindToIconConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not ToastKind kind)
        {
            return "○";
        }

        return kind switch
        {
            ToastKind.Success => "✓",
            ToastKind.Error => "✕",
            ToastKind.Warning => "⚠",
            _ => "○" // Info
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
