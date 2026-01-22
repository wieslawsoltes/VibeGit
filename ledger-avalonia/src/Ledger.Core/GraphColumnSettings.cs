namespace Ledger.Core;

public sealed record GraphColumnSettings
{
    public double? GraphWidth { get; init; }
    public double? RefsWidth { get; init; }
    public double? MessageWidth { get; init; }
    public double? MetaWidth { get; init; }
}
