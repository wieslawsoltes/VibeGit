namespace Ledger.Core;

public sealed record ErdSchema(
    string Framework,
    string Source,
    IReadOnlyList<ErdEntity> Entities,
    IReadOnlyList<ErdRelationship> Relationships);

public sealed record ErdEntity(
    string Name,
    IReadOnlyList<ErdAttribute> Attributes);

public sealed record ErdAttribute(
    string Name,
    string Type,
    IReadOnlyList<string> Constraints);

public sealed record ErdRelationship(
    string From,
    string To,
    string Cardinality,
    string Label);
