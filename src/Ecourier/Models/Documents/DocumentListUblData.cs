namespace Ecourier;

/// <summary>Identifiers extracted from a listed document.</summary>
public sealed record DocumentListUblData
{
    /// <summary>Business document number, if present.</summary>
    public required string? Id { get; init; }

    /// <summary>Business document UUID, if present.</summary>
    public required string? Uuid { get; init; }

    internal static DocumentListUblData Read(ModelReader json) => new()
    {
        Id = json.OptionalString("id"),
        Uuid = json.OptionalString("uuid"),
    };
}
