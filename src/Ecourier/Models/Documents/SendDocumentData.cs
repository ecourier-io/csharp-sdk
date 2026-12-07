namespace Ecourier;

/// <summary>What sending a document returns: the ID of the document.</summary>
public sealed record SendDocumentData
{
    /// <summary>The unique identifier of the document.</summary>
    public required string Id { get; init; }

    internal static SendDocumentData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
    };
}
