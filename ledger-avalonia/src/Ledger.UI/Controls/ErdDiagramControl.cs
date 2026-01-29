using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Ledger.Core;

namespace Ledger.UI.Controls;

public sealed class ErdDiagramControl : Control
{
    public static readonly StyledProperty<ErdSchema?> SchemaProperty =
        AvaloniaProperty.Register<ErdDiagramControl, ErdSchema?>(nameof(Schema));

    public ErdSchema? Schema
    {
        get => GetValue(SchemaProperty);
        set => SetValue(SchemaProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SchemaProperty)
        {
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (Schema is null || Schema.Entities.Count == 0)
        {
            DrawLabel(context, "No ERD data.", new Point(10, 10), ResolveBrush("TextMutedBrush", Brushes.Gray));
            return;
        }

        var padding = 20d;
        var gap = 16d;
        var entityWidth = 220d;
        var headerHeight = 24d;
        var lineHeight = 16d;
        var maxWidth = Math.Max(240, Bounds.Width - padding * 2);
        var columns = Math.Max(1, (int)(maxWidth / (entityWidth + gap)));

        var positions = new Dictionary<string, Rect>(StringComparer.OrdinalIgnoreCase);
        var y = padding;
        foreach (var row in Schema.Entities.Chunk(columns))
        {
            var rowHeights = row.Select(entity => headerHeight + Math.Max(1, entity.Attributes.Count) * lineHeight + 8).ToList();
            var maxRowHeight = rowHeights.DefaultIfEmpty(headerHeight + lineHeight).Max();
            var x = padding;
            var index = 0;

            foreach (var entity in row)
            {
                var height = rowHeights[index];
                var rect = new Rect(x, y, entityWidth, height);
                positions[entity.Name] = rect;
                DrawEntity(context, rect, entity);
                x += entityWidth + gap;
                index++;
            }

            y += maxRowHeight + gap;
        }

        foreach (var relationship in Schema.Relationships)
        {
            if (!positions.TryGetValue(relationship.From, out var fromRect) ||
                !positions.TryGetValue(relationship.To, out var toRect))
            {
                continue;
            }

            var start = new Point(fromRect.X + fromRect.Width / 2, fromRect.Y + fromRect.Height / 2);
            var end = new Point(toRect.X + toRect.Width / 2, toRect.Y + toRect.Height / 2);
            var pen = new Pen(ResolveBrush("BorderSubtleBrush", Brushes.Gray), 1);
            context.DrawLine(pen, start, end);

            if (!string.IsNullOrWhiteSpace(relationship.Label))
            {
                var mid = new Point((start.X + end.X) / 2, (start.Y + end.Y) / 2);
                DrawLabel(context, relationship.Label, new Point(mid.X + 4, mid.Y + 4), ResolveBrush("TextMutedBrush", Brushes.Gray), 9);
            }
        }
    }

    private void DrawEntity(DrawingContext context, Rect rect, ErdEntity entity)
    {
        var border = new Pen(ResolveBrush("BorderSubtleBrush", Brushes.Gray), 1);
        var fill = ResolveBrush("BgSecondaryBrush", Brushes.Transparent);
        context.DrawRectangle(fill, border, rect, 6);

        var headerRect = new Rect(rect.X, rect.Y, rect.Width, 24);
        context.FillRectangle(ResolveBrush("BgTertiaryBrush", Brushes.Transparent), headerRect);
        DrawLabel(context, entity.Name, new Point(rect.X + 8, rect.Y + 6), ResolveBrush("TextPrimaryBrush", Brushes.Black), 11);

        var y = rect.Y + 28;
        foreach (var attribute in entity.Attributes)
        {
            DrawLabel(context, $"{attribute.Name} : {attribute.Type}", new Point(rect.X + 8, y), ResolveBrush("TextMutedBrush", Brushes.Gray), 9);
            y += 16;
        }

        if (entity.Attributes.Count == 0)
        {
            DrawLabel(context, "No columns defined", new Point(rect.X + 8, y), ResolveBrush("TextMutedBrush", Brushes.Gray), 9);
        }
    }

    private void DrawLabel(DrawingContext context, string text, Point point, IBrush brush, double? fontSize = null)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Normal),
            fontSize ?? 10,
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
