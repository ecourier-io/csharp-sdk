namespace Ecourier;

/// <summary>A document, including its participants, delivery status, and UBL metadata.</summary>
public sealed record DocumentData
{
    /// <summary>eCourier document identifier (ULID).</summary>
    public required string Id { get; init; }

    /// <summary>The latest delivery status for the document.</summary>
    public required DocumentStatus Status { get; init; }

    /// <summary>Transport channel for the document (for example Peppol).</summary>
    public required Channel Channel { get; init; }

    /// <summary>Whether this document is on the Live network or the Test network.</summary>
    public required Mode Mode { get; init; }

    /// <summary>Whether this document was sent or received.</summary>
    public required Direction Direction { get; init; }

    /// <summary>Document type, for example Invoice or CreditNote.</summary>
    public required DocumentType Type { get; init; }

    /// <summary>The format the document was originally submitted in: XML or JSON.</summary>
    public required SubmissionFormat SubmissionFormat { get; init; }

    /// <summary>Sending party (participant) as routed on the network.</summary>
    public required DocumentParticipantData Sender { get; init; }

    /// <summary>Receiving party (participant) as routed on the network.</summary>
    public required DocumentParticipantData Recipient { get; init; }

    /// <summary>End-to-end message UUID of the latest successful delivery, when available.</summary>
    public required string? LatestE2eMessageUuid { get; init; }

    /// <summary>Transmission identifier from the latest successful delivery, when available.</summary>
    public required string? LatestE2eTransmissionId { get; init; }

    /// <summary>The company associated with the document, either as a sender or recipient.</summary>
    public required DocumentCompanyData? Company { get; init; }

    /// <summary>URL to open this document in the eCourier web portal.</summary>
    public required string WebUrl { get; init; }

    /// <summary>When the document was created, in UTC with whole seconds.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the document was transmitted between the two access points, in UTC with whole seconds.</summary>
    public required DateTimeOffset? TransmittedAt { get; init; }

    /// <summary>UBL identifiers and profile metadata extracted from the document, when present.</summary>
    public required DocumentUblData Ubl { get; init; }

    /// <summary>Validation errors and warnings found for this document, if any.</summary>
    public required DocumentValidationData Validation { get; init; }

    /// <summary>Delivery attempts for the document, oldest first. Empty for received documents.</summary>
    public required IReadOnlyList<DocumentAttemptData> Attempts { get; init; }

    internal static DocumentData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Status = json.Value("status", static value => new DocumentStatus(value)),
        Channel = json.Value("channel", static value => new Channel(value)),
        Mode = json.Value("mode", static value => new Mode(value)),
        Direction = json.Value("direction", static value => new Direction(value)),
        Type = json.Value("type", static value => new DocumentType(value)),
        SubmissionFormat = json.Value("submission_format", static value => new SubmissionFormat(value)),
        Sender = json.Object("sender", DocumentParticipantData.Read),
        Recipient = json.Object("recipient", DocumentParticipantData.Read),
        LatestE2eMessageUuid = json.OptionalString("latest_e2e_message_uuid"),
        LatestE2eTransmissionId = json.OptionalString("latest_e2e_transmission_id"),
        Company = json.OptionalObject("company", DocumentCompanyData.Read),
        WebUrl = json.String("web_url"),
        CreatedAt = json.Timestamp("created_at"),
        TransmittedAt = json.OptionalTimestamp("transmitted_at"),
        Ubl = json.Object("ubl", DocumentUblData.Read),
        Validation = json.Object("validation", DocumentValidationData.Read),
        Attempts = json.Objects("attempts", DocumentAttemptData.Read),
    };
}
