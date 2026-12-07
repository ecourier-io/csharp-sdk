namespace Ecourier;

/// <summary>A participant identifier, with its scheme.</summary>
public sealed record ParticipantIdentifier
{
    /// <summary>The scheme of the identifier.</summary>
    public required IdentifierScheme Scheme { get; init; }

    /// <summary>The identifier itself. At most 50 characters.</summary>
    public required string Id { get; init; }

    internal static void Write(ModelWriter json, ParticipantIdentifier value)
    {
        json.Value("scheme", value.Scheme);
        json.String("id", value.Id);
    }
}
