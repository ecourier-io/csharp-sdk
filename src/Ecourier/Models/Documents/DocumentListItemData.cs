namespace Ecourier;

/// <summary>A sent or received document in a list of documents.</summary>
public sealed record DocumentListItemData
{
    /// <summary>eCourier document identifier (ULID).</summary>
    public required string Id { get; init; }

    /// <summary>The latest delivery status for the document.</summary>
    public required DocumentStatus Status { get; init; }

    /// <summary>Transport channel for the document (for example Peppol).</summary>
    public required Channel Channel { get; init; }

    /// <summary>Whether this document was sent or received.</summary>
    public required Direction Direction { get; init; }

    /// <summary>Document type, for example Invoice or CreditNote.</summary>
    public required DocumentType Type { get; init; }

    /// <summary>When the document was created, in UTC with whole seconds.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>The company associated with the document, either as a sender or recipient.</summary>
    public required DocumentCompanyData? Company { get; init; }

    /// <summary>Identifiers in the business document.</summary>
    public required DocumentListUblData Ubl { get; init; }

    /// <summary>URL to open this document in the eCourier web portal.</summary>
    public required string WebUrl { get; init; }

    internal static DocumentListItemData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Status = json.Value("status", static value => new DocumentStatus(value)),
        Channel = json.Value("channel", static value => new Channel(value)),
        Direction = json.Value("direction", static value => new Direction(value)),
        Type = json.Value("type", static value => new DocumentType(value)),
        CreatedAt = json.Timestamp("created_at"),
        Company = json.OptionalObject("company", DocumentCompanyData.Read),
        Ubl = json.Object("ubl", DocumentListUblData.Read),
        WebUrl = json.String("web_url"),
    };
}
