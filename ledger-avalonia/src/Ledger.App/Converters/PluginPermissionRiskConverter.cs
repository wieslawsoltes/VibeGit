using Avalonia.Data.Converters;
using Ledger.App.Models;
using Ledger.Core;
using System;
using System.Globalization;

namespace Ledger.App.Converters;

public sealed class PluginPermissionRiskConverter : IValueConverter
{
    public static PluginPermissionRiskConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is PluginPermission permission
            ? PluginPermissionCatalog.GetRisk(permission)
            : string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
