using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Ledger.Core;

namespace Ledger.UI.Controls;

public enum ContributorBucketSize
{
    Day,
    Week,
    Month
}

public sealed class ContributorChartControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<ContributorStat>> ItemsProperty =
        AvaloniaProperty.Register<ContributorChartControl, IReadOnlyList<ContributorStat>>(nameof(Items), Array.Empty<ContributorStat>());

    public static readonly StyledProperty<int> TopNProperty =
        AvaloniaProperty.Register<ContributorChartControl, int>(nameof(TopN), 10);

    public static readonly StyledProperty<ContributorBucketSize> BucketSizeProperty =
        AvaloniaProperty.Register<ContributorChartControl, ContributorBucketSize>(nameof(BucketSize), ContributorBucketSize.Week);

    public static readonly StyledProperty<bool> InvertedThemeProperty =
        AvaloniaProperty.Register<ContributorChartControl, bool>(nameof(InvertedTheme), true);

    public IReadOnlyList<ContributorStat> Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public int TopN
    {
        get => GetValue(TopNProperty);
        set => SetValue(TopNProperty, value);
    }

    public ContributorBucketSize BucketSize
    {
        get => GetValue(BucketSizeProperty);
        set => SetValue(BucketSizeProperty, value);
    }

    public bool InvertedTheme
    {
        get => GetValue(InvertedThemeProperty);
        set => SetValue(InvertedThemeProperty, value);
    }

    private INotifyCollectionChanged? _collectionChanged;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ItemsProperty)
        {
            if (_collectionChanged is not null)
            {
                _collectionChanged.CollectionChanged -= OnItemsCollectionChanged;
            }

            _collectionChanged = change.NewValue as INotifyCollectionChanged;
            if (_collectionChanged is not null)
            {
                _collectionChanged.CollectionChanged += OnItemsCollectionChanged;
            }
        }

        if (change.Property == ItemsProperty ||
            change.Property == TopNProperty ||
            change.Property == BucketSizeProperty ||
            change.Property == InvertedThemeProperty)
        {
            InvalidateVisual();
        }
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var items = Items;
        if (items.Count == 0)
        {
            DrawEmptyState(context, "No contributor data.");
            return;
        }

        var grouped = items
            .GroupBy(item => $"{item.Name}|{item.Email}")
            .Select(group => new
            {
                Key = group.Key,
                Name = group.First().Name,
                Email = group.First().Email,
                Dates = group.Select(x => x.Date).ToList(),
                Total = group.Count()
            })
            .OrderByDescending(x => x.Total)
            .Take(Math.Max(1, TopN))
            .ToList();

        if (grouped.Count == 0)
        {
            DrawEmptyState(context, "No contributor data.");
            return;
        }

        var minDate = items.Min(x => x.Date);
        var maxDate = items.Max(x => x.Date);
        var buckets = BuildBuckets(minDate, maxDate, BucketSize);
        if (buckets.Count < 2)
        {
            DrawEmptyState(context, "Not enough data.");
            return;
        }

        var series = grouped
            .Select(group => new
            {
                group.Name,
                Counts = BuildSeries(group.Dates, buckets)
            })
            .ToList();

        var maxCount = series.SelectMany(s => s.Counts).DefaultIfEmpty(1).Max();

        var bounds = Bounds;
        var width = Math.Max(200, bounds.Width);
        var height = Math.Max(200, bounds.Height);
        var labelWidth = 140;
        var topPadding = 20;
        var bottomPadding = 20;
        var chartWidth = width - labelWidth - 10;
        var rowHeight = (height - topPadding - bottomPadding) / series.Count;
        var yScale = rowHeight * 0.6 / Math.Max(1, maxCount);
        var xScale = buckets.Count > 1 ? chartWidth / (buckets.Count - 1) : chartWidth;

        var lineBrush = ResolveBrush("TextPrimaryBrush", InvertedTheme ? Brushes.White : Brushes.Black);
        var mutedBrush = ResolveBrush("TextMutedBrush", InvertedTheme ? Brushes.Gray : Brushes.Gray);
        var pen = new Pen(lineBrush, 1);

        for (var i = 0; i < series.Count; i++)
        {
            var baseY = topPadding + i * rowHeight + rowHeight * 0.8;
            var points = new List<Point>();
            for (var j = 0; j < series[i].Counts.Count; j++)
            {
                var x = labelWidth + j * xScale;
                var y = baseY - series[i].Counts[j] * yScale;
                points.Add(new Point(x, y));
            }

            if (points.Count > 1)
            {
                var geometry = new StreamGeometry();
                using (var ctx = geometry.Open())
                {
                    ctx.BeginFigure(points[0], false);
                    for (var p = 1; p < points.Count; p++)
                    {
                        ctx.LineTo(points[p]);
                    }
                }
                context.DrawGeometry(null, pen, geometry);
            }

            DrawLabel(context, series[i].Name, new Point(4, baseY - rowHeight * 0.6), mutedBrush);
        }
    }

    private static List<DateTimeOffset> BuildBuckets(DateTimeOffset minDate, DateTimeOffset maxDate, ContributorBucketSize bucketSize)
    {
        var buckets = new List<DateTimeOffset>();
        var current = bucketSize switch
        {
            ContributorBucketSize.Month => new DateTimeOffset(minDate.Year, minDate.Month, 1, 0, 0, 0, minDate.Offset),
            ContributorBucketSize.Week => StartOfWeek(minDate),
            _ => new DateTimeOffset(minDate.Year, minDate.Month, minDate.Day, 0, 0, 0, minDate.Offset)
        };

        while (current <= maxDate)
        {
            buckets.Add(current);
            current = bucketSize switch
            {
                ContributorBucketSize.Month => current.AddMonths(1),
                ContributorBucketSize.Week => current.AddDays(7),
                _ => current.AddDays(1)
            };
        }

        return buckets;
    }

    private static List<int> BuildSeries(IEnumerable<DateTimeOffset> dates, IReadOnlyList<DateTimeOffset> buckets)
    {
        var counts = new int[buckets.Count];
        foreach (var date in dates)
        {
            var bucketIndex = FindBucketIndex(date, buckets);
            if (bucketIndex >= 0 && bucketIndex < counts.Length)
            {
                counts[bucketIndex]++;
            }
        }

        return counts.ToList();
    }

    private static int FindBucketIndex(DateTimeOffset date, IReadOnlyList<DateTimeOffset> buckets)
    {
        for (var i = buckets.Count - 1; i >= 0; i--)
        {
            if (date >= buckets[i])
            {
                return i;
            }
        }

        return 0;
    }

    private static DateTimeOffset StartOfWeek(DateTimeOffset date)
    {
        var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
        var start = date.AddDays(-diff).Date;
        return new DateTimeOffset(start, date.Offset);
    }

    private void DrawEmptyState(DrawingContext context, string message)
    {
        var brush = ResolveBrush("TextMutedBrush", Brushes.Gray);
        DrawLabel(context, message, new Point(10, 10), brush);
    }

    private void DrawLabel(DrawingContext context, string text, Point point, IBrush brush)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Normal),
            10,
            brush);

        context.DrawText(formatted, point);
    }

    private IBrush ResolveBrush(string key, IBrush fallback)
    {
        return this.TryFindResource(key, out var resource) && resource is IBrush brush
            ? brush
            : fallback;
    }
}
