namespace Ecourier;

/// <summary>One attempt to deliver a document.</summary>
public sealed record DocumentAttemptData
{
    /// <summary>Outcome of the delivery attempt.</summary>
    public required DocumentAttemptStatus Status { get; init; }

    /// <summary>Human-readable description of why the attempt failed, when available.</summary>
    public required string? ErrorMessage { get; init; }

    /// <summary>End-to-end message UUID used for this attempt.</summary>
    public required string E2eMessageUuid { get; init; }

    /// <summary>Transmission identifier assigned by the network, when the attempt succeeded.</summary>
    public required string? E2eTransmissionId { get; init; }

    /// <summary>When the attempt was started, in UTC with whole seconds.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    internal static DocumentAttemptData Read(ModelReader json) => new()
    {
        Status = json.Value("status", static value => new DocumentAttemptStatus(value)),
        ErrorMessage = json.OptionalString("error_message"),
        E2eMessageUuid = json.String("e2e_message_uuid"),
        E2eTransmissionId = json.OptionalString("e2e_transmission_id"),
        CreatedAt = json.Timestamp("created_at"),
    };
}
