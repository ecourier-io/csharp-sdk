namespace Ecourier;

/// <summary>UBL identifiers and profile metadata extracted from a document.</summary>
public sealed record DocumentUblData
{
    /// <summary>UBL document identifier (often the business document number), when extracted.</summary>
    public required string? Id { get; init; }

    /// <summary>UBL UUID for the document instance, when extracted.</summary>
    public required string? Uuid { get; init; }

    /// <summary>UBL ProfileID value when extracted from the document.</summary>
    public required string? ProfileId { get; init; }

    /// <summary>UBL CustomizationID value when extracted from the document.</summary>
    public required string? CustomizationId { get; init; }

    internal static DocumentUblData Read(ModelReader json) => new()
    {
        Id = json.OptionalString("id"),
        Uuid = json.OptionalString("uuid"),
        ProfileId = json.OptionalString("profile_id"),
        CustomizationId = json.OptionalString("customization_id"),
    };
}
