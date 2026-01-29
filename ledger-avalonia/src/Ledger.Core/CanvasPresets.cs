namespace Ledger.Core;

public static class CanvasPresets
{
    public static readonly IReadOnlyList<CanvasConfig> Presets = new List<CanvasConfig>
    {
        new()
        {
            Id = "radar",
            Name = "Radar",
            Icon = "⊞",
            IsPreset = true,
            Columns = new List<CanvasColumnConfig>
            {
                new() { Id = "radar-prs", SlotType = "list", Panel = "pr-list", Width = null, MinWidth = 150, Label = "Pull Requests", Icon = "⊕", Collapsible = true },
                new() { Id = "radar-worktrees", SlotType = "list", Panel = "worktree-list", Width = null, MinWidth = 150, Label = "Worktrees", Icon = "⊙", Collapsible = true },
                new() { Id = "radar-commits", SlotType = "list", Panel = "commit-list", Width = null, MinWidth = 150, Label = "Commits", Icon = "◉", Collapsible = true },
                new() { Id = "radar-branches", SlotType = "list", Panel = "branch-list", Width = null, MinWidth = 150, Label = "Branches", Icon = "⎇", Collapsible = true },
                new() { Id = "radar-remotes", SlotType = "list", Panel = "remote-list", Width = null, MinWidth = 150, Label = "Remotes", Icon = "◈", Collapsible = true },
                new() { Id = "radar-stashes", SlotType = "list", Panel = "stash-list", Width = null, MinWidth = 150, Label = "Stashes", Icon = "⊡", Collapsible = true },
                new() { Id = "radar-editor", SlotType = "editor", Panel = "editor", Width = 400, MinWidth = 300, Label = "Editor", Icon = "◇", Collapsible = true, Visible = false }
            }
        },
        new()
        {
            Id = "focus",
            Name = "Focus",
            Icon = "☰",
            IsPreset = true,
            Columns = new List<CanvasColumnConfig>
            {
                new() { Id = "focus-sidebar", SlotType = "list", Panel = "sidebar", Width = 240, MinWidth = 200, Label = "All", Icon = "☰", Collapsible = true },
                new() { Id = "focus-viz", SlotType = "viz", Panel = "git-graph", Width = null, MinWidth = 320, Label = "History", Icon = "◉", Collapsible = true },
                new() { Id = "focus-editor", SlotType = "editor", Panel = "editor", Width = 420, MinWidth = 320, Label = "Editor", Icon = "◇", Collapsible = true }
            }
        },
        new()
        {
            Id = "graph",
            Name = "Graph",
            Icon = "◉",
            IsPreset = true,
            Columns = new List<CanvasColumnConfig>
            {
                new() { Id = "graph-viz", SlotType = "viz", Panel = "git-graph", Width = null, MinWidth = 400, Label = "History", Icon = "◉" }
            }
        }
    };
}
