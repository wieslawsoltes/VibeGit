using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Ledger.Core;

namespace Ledger.UI.Controls;

public sealed class TechTreeControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<MergeCommitInfo>> CommitsProperty =
        AvaloniaProperty.Register<TechTreeControl, IReadOnlyList<MergeCommitInfo>>(nameof(Commits), Array.Empty<MergeCommitInfo>());

    public static readonly StyledProperty<int> MaxNodesProperty =
        AvaloniaProperty.Register<TechTreeControl, int>(nameof(MaxNodes), 25);

    public IReadOnlyList<MergeCommitInfo> Commits
    {
        get => GetValue(CommitsProperty);
        set => SetValue(CommitsProperty, value);
    }

    public int MaxNodes
    {
        get => GetValue(MaxNodesProperty);
        set => SetValue(MaxNodesProperty, value);
    }

    private INotifyCollectionChanged? _collectionChanged;

    private static readonly Dictionary<string, (double Width, double Height)> SizeConfig = new()
    {
        ["xs"] = (140, 44),
        ["sm"] = (170, 56),
        ["md"] = (200, 70),
        ["lg"] = (240, 90),
        ["xl"] = (280, 110)
    };

    private static readonly Dictionary<string, Color> BranchColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["feature"] = Color.Parse("#56c8ff"),
        ["fix"] = Color.Parse("#ff9640"),
        ["chore"] = Color.Parse("#a080ff"),
        ["refactor"] = Color.Parse("#40d9c0"),
        ["docs"] = Color.Parse("#6080ff"),
        ["test"] = Color.Parse("#60d060"),
        ["release"] = Color.Parse("#ffc040"),
        ["unknown"] = Color.Parse("#c0c8d0")
    };

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CommitsProperty)
        {
            if (_collectionChanged is not null)
            {
                _collectionChanged.CollectionChanged -= OnCommitsChanged;
            }

            _collectionChanged = change.NewValue as INotifyCollectionChanged;
            if (_collectionChanged is not null)
            {
                _collectionChanged.CollectionChanged += OnCommitsChanged;
            }
        }

        if (change.Property == CommitsProperty || change.Property == MaxNodesProperty)
        {
            InvalidateVisual();
        }
    }

    private void OnCommitsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var nodes = BuildNodes();
        if (nodes.Count == 0)
        {
            DrawEmptyState(context, "No merge data.");
            return;
        }

        var bounds = Bounds;
        var padding = 30d;
        var rowGap = 60d;
        var nodeGap = 40d;
        var maxRowWidth = Math.Max(bounds.Width - padding * 2, 600);

        var rows = new List<List<TechNode>>();
        var currentRow = new List<TechNode>();
        var currentWidth = 0d;

        foreach (var node in nodes)
        {
            var width = node.Size.Width;
            if (currentRow.Count > 0 && currentWidth + width + nodeGap > maxRowWidth)
            {
                rows.Add(currentRow);
                currentRow = new List<TechNode>();
                currentWidth = 0;
            }

            currentRow.Add(node);
            currentWidth += width + nodeGap;
        }

        if (currentRow.Count > 0)
        {
            rows.Add(currentRow);
        }

        var positioned = new List<TechNode>();
        var y = padding;
        var maxWidth = maxRowWidth;

        foreach (var row in rows)
        {
            var rowWidth = row.Sum(n => n.Size.Width) + nodeGap * Math.Max(0, row.Count - 1);
            maxWidth = Math.Max(maxWidth, rowWidth);
            var rowHeight = row.Max(n => n.Size.Height);
            var startX = padding + (maxRowWidth - rowWidth) / 2;

            foreach (var node in row)
            {
                var center = new Point(startX + node.Size.Width / 2, y + rowHeight / 2);
                positioned.Add(node with { Center = center });
                startX += node.Size.Width + nodeGap;
            }

            y += rowHeight + rowGap;
        }

        var mainCenter = new Point(padding + maxRowWidth / 2, y + 40);
        var linePen = new Pen(ResolveBrush("BorderSubtleBrush", Brushes.Gray), 1);

        foreach (var node in positioned)
        {
            var start = new Point(node.Center.X, node.Center.Y + node.Size.Height / 2);
            context.DrawLine(linePen, start, mainCenter);
        }

        foreach (var node in positioned)
        {
            var rect = new Rect(
                node.Center.X - node.Size.Width / 2,
                node.Center.Y - node.Size.Height / 2,
                node.Size.Width,
                node.Size.Height);

            var color = BranchColors.TryGetValue(node.BranchType, out var branchColor)
                ? branchColor
                : BranchColors["unknown"];

            var fill = new SolidColorBrush(color, 0.15);
            var border = new Pen(new SolidColorBrush(color), 1.5);
            context.DrawRectangle(fill, border, rect, 6);

            DrawLabel(context, node.BranchName, new Point(rect.X + 8, rect.Y + 6), ResolveBrush("TextPrimaryBrush", Brushes.Black));
            DrawLabel(context, node.Commit.Subject, new Point(rect.X + 8, rect.Y + 22), ResolveBrush("TextMutedBrush", Brushes.Gray));
            DrawLabel(context, $"+{node.Commit.Additions} / -{node.Commit.Deletions}", new Point(rect.X + 8, rect.Y + 38), ResolveBrush("TextMutedBrush", Brushes.Gray));
        }

        var mainRect = new Rect(mainCenter.X - 80, mainCenter.Y - 24, 160, 48);
        context.DrawRectangle(ResolveBrush("BgSecondaryBrush", Brushes.Transparent), linePen, mainRect, 6);
        DrawLabel(context, "MAIN", new Point(mainRect.X + 50, mainRect.Y + 14), ResolveBrush("TextPrimaryBrush", Brushes.Black));
    }

    private List<TechNode> BuildNodes()
    {
        var list = Commits.Take(Math.Max(1, MaxNodes)).ToList();
        if (list.Count == 0)
        {
            return new List<TechNode>();
        }

        var nodes = list.Select(commit =>
        {
            var branchName = ParseMergeCommitMessage(commit.Subject);
            var branchType = GetBranchType(branchName);
            var total = commit.Additions + commit.Deletions;
            return new TechNode(commit, branchName, branchType, total);
        }).ToList();

        AssignSizeTiers(nodes);
        return nodes;
    }

    private static void AssignSizeTiers(List<TechNode> nodes)
    {
        var sorted = nodes
            .OrderBy(n => n.TotalChanges)
            .ToList();

        var count = sorted.Count;
        for (var i = 0; i < count; i++)
        {
            var percentile = count == 0 ? 0 : (double)i / count;
            var tier = percentile switch
            {
                < 0.1 => "xs",
                < 0.3 => "sm",
                < 0.6 => "md",
                < 0.85 => "lg",
                _ => "xl"
            };

            var node = sorted[i];
            node.Size = SizeConfig[tier];
        }
    }

    private static string GetBranchType(string branchName)
    {
        var lower = branchName.ToLowerInvariant();
        if (lower.StartsWith("feature/") || lower.StartsWith("feat/")) return "feature";
        if (lower.StartsWith("fix/") || lower.StartsWith("bugfix/") || lower.StartsWith("hotfix/")) return "fix";
        if (lower.StartsWith("chore/") || lower.StartsWith("deps/") || lower.StartsWith("build/")) return "chore";
        if (lower.StartsWith("refactor/")) return "refactor";
        if (lower.StartsWith("docs/") || lower.StartsWith("doc/")) return "docs";
        if (lower.StartsWith("test/") || lower.StartsWith("tests/")) return "test";
        if (lower.StartsWith("release/") || lower.StartsWith("v")) return "release";
        return "unknown";
    }

    private static string ParseMergeCommitMessage(string message)
    {
        var prMatch = Regex.Match(message, @"Merge pull request #(\d+) from [^/]+/(.+)");
        if (prMatch.Success)
        {
            return prMatch.Groups[2].Value;
        }

        var branchMatch = Regex.Match(message, @"Merge branch '([^']+)'");
        if (branchMatch.Success)
        {
            return branchMatch.Groups[1].Value;
        }

        var intoMatch = Regex.Match(message, @"Merge (\S+) into");
        if (intoMatch.Success)
        {
            return intoMatch.Groups[1].Value;
        }

        return message.Split('\n')[0];
    }

    private void DrawEmptyState(DrawingContext context, string message)
    {
        DrawLabel(context, message, new Point(10, 10), ResolveBrush("TextMutedBrush", Brushes.Gray));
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

    private sealed record TechNode(MergeCommitInfo Commit, string BranchName, string BranchType, int TotalChanges)
    {
        public (double Width, double Height) Size { get; set; } = SizeConfig["md"];
        public Point Center { get; set; }
    }
}
