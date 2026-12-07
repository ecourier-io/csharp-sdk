using System.Text.Json;

namespace Ecourier;

/// <summary>Metadata shared by all webhook deliveries.</summary>
public abstract record WebhookEvent
{
    private protected WebhookEvent() { }

    /// <summary>
    /// Unique identifier for the webhook event. Can be used for deduplication: it stays the same across retries.
    /// </summary>
    public required string EventId { get; init; }

    /// <summary>
    /// Event type for this delivery. <see cref="WebhookEventType.Unknown"/> for a type this version of the SDK does not
    /// know.
    /// </summary>
    public required WebhookEventType Event { get; init; }

    /// <summary>When the event was recorded (same moment as the webhook dispatch), in UTC with whole seconds.</summary>
    public DateTimeOffset? OccurredAt { get; init; }

    /// <summary>Version of the webhook event schema.</summary>
    public int? Version { get; init; }

    /// <summary>The ID of the team that the webhook event belongs to.</summary>
    public string? TeamId { get; init; }

    /// <summary>The mode where the webhook event was triggered.</summary>
    public Mode? Mode { get; init; }

    /// <summary>
    /// The ID of the company that the webhook event belongs to. Null if the company has since been deleted, or if the
    /// event isn't tied to a specific company.
    /// </summary>
    public string? CompanyId { get; init; }
}

/// <summary>An event about a document, with a snapshot of the document.</summary>
/// <remarks>
/// A field can be empty in an event recorded before the field was introduced, even one that a document read from the
/// API always has. An empty list has no items. An empty string or object is null. An empty <see cref="DateTimeOffset"/>
/// is its default value, and an empty enum value is one whose string is empty.
/// </remarks>
public sealed record DocumentWebhook : WebhookEvent
{
    /// <summary>
    /// Snapshot of the document this webhook refers to, including participants and UBL metadata, as it was when the
    /// event occurred. A field can be empty in an event that is older than the field.
    /// </summary>
    public required DocumentData Document { get; init; }
}

/// <summary>A delivery of an event type introduced after this version of the SDK.</summary>
public sealed record UnknownWebhook : WebhookEvent
{
    /// <summary>The event type as the API sent it.</summary>
    public required string EventName { get; init; }

    /// <summary>Event-specific payload, kept as it came. An absent payload has ValueKind Undefined.</summary>
    public JsonElement Payload { get; init; }
}
