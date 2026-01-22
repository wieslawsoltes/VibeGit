using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Ledger.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ledger.App.Controls;

public sealed class GitGraphControl : Control
{
    public static readonly StyledProperty<IReadOnlyList<CommitInfo>> CommitsProperty =
        AvaloniaProperty.Register<GitGraphControl, IReadOnlyList<CommitInfo>>(nameof(Commits), Array.Empty<CommitInfo>());

    public static readonly StyledProperty<CommitInfo?> SelectedCommitProperty =
        AvaloniaProperty.Register<GitGraphControl, CommitInfo?>(nameof(SelectedCommit));

    public static readonly StyledProperty<double> RowHeightProperty =
        AvaloniaProperty.Register<GitGraphControl, double>(nameof(RowHeight), 36d);

    public static readonly StyledProperty<double> LaneWidthProperty =
        AvaloniaProperty.Register<GitGraphControl, double>(nameof(LaneWidth), 16d);

    public static readonly StyledProperty<double> NodeRadiusProperty =
        AvaloniaProperty.Register<GitGraphControl, double>(nameof(NodeRadius), 4d);

    public static readonly StyledProperty<bool> ShowGraphProperty =
        AvaloniaProperty.Register<GitGraphControl, bool>(nameof(ShowGraph), true);

    public IReadOnlyList<CommitInfo> Commits
    {
        get => GetValue(CommitsProperty);
        set => SetValue(CommitsProperty, value);
    }

    public CommitInfo? SelectedCommit
    {
        get => GetValue(SelectedCommitProperty);
        set => SetValue(SelectedCommitProperty, value);
    }

    public double RowHeight
    {
        get => GetValue(RowHeightProperty);
        set => SetValue(RowHeightProperty, value);
    }

    public double LaneWidth
    {
        get => GetValue(LaneWidthProperty);
        set => SetValue(LaneWidthProperty, value);
    }

    public double NodeRadius
    {
        get => GetValue(NodeRadiusProperty);
        set => SetValue(NodeRadiusProperty, value);
    }

    public bool ShowGraph
    {
        get => GetValue(ShowGraphProperty);
        set => SetValue(ShowGraphProperty, value);
    }

    public event EventHandler<CommitInfo>? CommitSelected;
    public event EventHandler<CommitInfo>? CommitDoubleClicked;

    private static readonly Color[] LaneColors =
    {
        Color.Parse("#5B9BD5"),
        Color.Parse("#70AD47"),
        Color.Parse("#ED7D31"),
        Color.Parse("#7030A0"),
        Color.Parse("#FFC000"),
        Color.Parse("#C00000"),
        Color.Parse("#00B0F0"),
        Color.Parse("#FF6699")
    };

    protected override Size MeasureOverride(Size availableSize)
    {
        if (!ShowGraph || Commits.Count == 0)
        {
            return new Size(0, 0);
        }

        var (_, maxLane) = BuildLanes(Commits);
        var graphWidth = GetGraphWidth(maxLane);
        var height = Commits.Count * RowHeight;
        return new Size(graphWidth, height);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (!ShowGraph || Commits.Count == 0)
        {
            return;
        }

        var (lanes, maxLane) = BuildLanes(Commits);
        var graphWidth = GetGraphWidth(maxLane);
        var height = Commits.Count * RowHeight;

        var commitIndex = Commits
            .Select((commit, index) => new { commit.Hash, Index = index })
            .ToDictionary(x => x.Hash, x => x.Index, StringComparer.OrdinalIgnoreCase);

        context.FillRectangle(Brushes.Transparent, new Rect(0, 0, graphWidth, height));

        for (var i = 0; i < Commits.Count; i++)
        {
            var commit = Commits[i];
            var lane = lanes.TryGetValue(commit.Hash, out var laneIndex) ? laneIndex : 0;
            var x = 10 + lane * LaneWidth;
            var y = i * RowHeight + RowHeight / 2;
            var color = LaneColors[lane % LaneColors.Length];
            var pen = new Pen(new SolidColorBrush(color), 2);

            foreach (var parentHash in commit.Parents)
            {
                if (!commitIndex.TryGetValue(parentHash, out var parentIndex))
                {
                    continue;
                }

                var parentLane = lanes.TryGetValue(parentHash, out var parentLaneIndex) ? parentLaneIndex : lane;
                var px = 10 + parentLane * LaneWidth;
                var py = parentIndex * RowHeight + RowHeight / 2;
                var parentColor = LaneColors[parentLane % LaneColors.Length];
                var parentPen = new Pen(new SolidColorBrush(parentColor), 2);

                if (lane == parentLane)
                {
                    context.DrawLine(pen, new Point(x, y), new Point(px, py));
                }
                else
                {
                    var midY = (y + py) / 2;
                    var geometry = new StreamGeometry();
                    using (var ctx = geometry.Open())
                    {
                        ctx.BeginFigure(new Point(x, y), false);
                        ctx.CubicBezierTo(new Point(x, midY), new Point(px, midY), new Point(px, py));
                    }
                    context.DrawGeometry(null, parentPen, geometry);
                }
            }
        }

        for (var i = 0; i < Commits.Count; i++)
        {
            var commit = Commits[i];
            var lane = lanes.TryGetValue(commit.Hash, out var laneIndex) ? laneIndex : 0;
            var x = 10 + lane * LaneWidth;
            var y = i * RowHeight + RowHeight / 2;
            var color = LaneColors[lane % LaneColors.Length];
            var brush = new SolidColorBrush(color);
            var pen = new Pen(brush, 2);
            var isSelected = SelectedCommit?.Hash == commit.Hash;

            if (isSelected)
            {
                context.DrawEllipse(null, new Pen(brush, 2), new Point(x, y), NodeRadius + 3, NodeRadius + 3);
            }

            if (commit.IsMerge)
            {
                context.DrawEllipse(Brushes.White, pen, new Point(x, y), NodeRadius + 1, NodeRadius + 1);
            }
            else
            {
                context.DrawEllipse(brush, null, new Point(x, y), NodeRadius, NodeRadius);
            }
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (Commits.Count == 0)
        {
            return;
        }

        var point = e.GetPosition(this);
        var index = (int)(point.Y / RowHeight);
        if (index < 0 || index >= Commits.Count)
        {
            return;
        }

        var commit = Commits[index];
        CommitSelected?.Invoke(this, commit);

        if (e.ClickCount >= 2)
        {
            CommitDoubleClicked?.Invoke(this, commit);
        }
    }

    private double GetGraphWidth(int maxLane)
    {
        return (maxLane + 1) * LaneWidth + 20;
    }

    private static (Dictionary<string, int> lanes, int maxLane) BuildLanes(IReadOnlyList<CommitInfo> commits)
    {
        var laneMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var active = new HashSet<int>();
        var maxLane = 0;

        foreach (var commit in commits)
        {
            if (!laneMap.TryGetValue(commit.Hash, out var lane))
            {
                lane = 0;
                while (active.Contains(lane))
                {
                    lane++;
                }
                laneMap[commit.Hash] = lane;
            }

            active.Add(lane);
            maxLane = Math.Max(maxLane, lane);

            for (var i = 0; i < commit.Parents.Count; i++)
            {
                var parentHash = commit.Parents[i];
                if (laneMap.ContainsKey(parentHash))
                {
                    continue;
                }

                if (i == 0)
                {
                    laneMap[parentHash] = lane;
                }
                else
                {
                    var parentLane = 0;
                    while (active.Contains(parentLane) || parentLane == lane)
                    {
                        parentLane++;
                    }
                    laneMap[parentHash] = parentLane;
                    active.Add(parentLane);
                    maxLane = Math.Max(maxLane, parentLane);
                }
            }

            if (commit.Parents.Count == 0)
            {
                active.Remove(lane);
            }
        }

        return (laneMap, maxLane);
    }
}
