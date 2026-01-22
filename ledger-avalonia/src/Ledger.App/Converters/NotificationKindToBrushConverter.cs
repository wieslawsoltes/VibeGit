using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Ledger.App.ViewModels;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class NotificationKindToBrushConverter : IValueConverter
{
    public static NotificationKindToBrushConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not ToastKind kind)
        {
            return Brushes.Transparent;
        }

        var key = kind switch
        {
            ToastKind.Success => "SuccessBrush",
            ToastKind.Warning => "WarningBrush",
            ToastKind.Error => "ErrorBrush",
            _ => "InfoBrush"
        };

        if (Application.Current?.Resources.TryGetValue(key, out var brush) == true && brush is IBrush result)
        {
            return result;
        }

        return kind switch
        {
            ToastKind.Success => Brush.Parse("#34C759"),
            ToastKind.Warning => Brush.Parse("#F4B400"),
            ToastKind.Error => Brush.Parse("#F44336"),
            _ => Brush.Parse("#4285F4")
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
