using Avalonia.Data.Converters;
using Ledger.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Ledger.App.Converters;

public sealed class PullRequestFileCommentCountConverter : IMultiValueConverter
{
    public static PullRequestFileCommentCountConverter Instance { get; } = new();

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2)
        {
            return IsHasParameter(parameter) ? false : 0;
        }

        var path = values[0]?.ToString();
        var comments = values[1] as IEnumerable<PullRequestReviewComment>;
        if (string.IsNullOrWhiteSpace(path) || comments is null)
        {
            return IsHasParameter(parameter) ? false : 0;
        }

        var count = comments.Count(c => string.Equals(c.Path, path, StringComparison.Ordinal));
        return IsHasParameter(parameter) ? count > 0 : count;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    private static bool IsHasParameter(object? parameter)
    {
        return string.Equals(parameter?.ToString(), "has", StringComparison.OrdinalIgnoreCase);
    }
}
