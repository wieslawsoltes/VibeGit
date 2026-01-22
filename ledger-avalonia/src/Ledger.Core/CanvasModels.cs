namespace Ledger.Core;

public sealed record CanvasColumnConfig
{
    public string Id { get; init; } = string.Empty;
    public string SlotType { get; init; } = string.Empty; // list | editor | viz
    public string Panel { get; init; } = string.Empty;
    public double? Width { get; init; }
    public double? MinWidth { get; init; }
    public string? Label { get; init; }
    public string? Icon { get; init; }
    public bool? Visible { get; init; }
    public bool? Collapsible { get; init; }
}

public sealed record CanvasConfig
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string? Icon { get; init; }
    public bool IsPreset { get; init; }
    public IReadOnlyList<CanvasColumnConfig> Columns { get; init; } = Array.Empty<CanvasColumnConfig>();
}
