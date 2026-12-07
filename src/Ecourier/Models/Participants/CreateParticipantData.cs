namespace Ecourier;

/// <summary>The participant to create.</summary>
public sealed record CreateParticipantData
{
    /// <summary>The company this participant is registered for.</summary>
    public required string CompanyId { get; init; }

    /// <summary>Participant identifier scheme.</summary>
    public required IdentifierScheme Scheme { get; init; }

    /// <summary>
    /// The identifier the participant is addressed by on the network, such as a GLN or a VAT number. Not an eCourier
    /// ID: eCourier gives the participant its own <see cref="ParticipantData.Id"/> once it's created. At most 50
    /// characters.
    /// </summary>
    /// <remarks>
    /// Required unless <see cref="Scheme"/> is <c>GLN</c>. For <c>GLN</c>, this is optional: supply your own GLN to use
    /// it directly (bring-your-own), or leave it null to have one assigned automatically. It must have the identifier
    /// format given for the scheme.
    /// </remarks>
    public string? Identifier
    {
        get;
        init
        {
            field = value;
            HasIdentifier = true;
        }
    }

    internal bool HasIdentifier { get; private init; }

    /// <summary>Channels to register the participant on. At least one.</summary>
    public required IReadOnlyList<Channel> Channels { get; init; }

    /// <summary>The capability set to register the participant with. Leave it null to use the default.</summary>
    public string? CapabilitySetId
    {
        get;
        init
        {
            field = value;
            HasCapabilitySetId = true;
        }
    }

    internal bool HasCapabilitySetId { get; private init; }

    internal static void Write(ModelWriter json, CreateParticipantData value)
    {
        json.String("company_id", value.CompanyId);
        json.Value("scheme", value.Scheme);
        json.When(value.HasIdentifier).String("identifier", value.Identifier);
        json.Values("channels", value.Channels);
        json.When(value.HasCapabilitySetId).String("capability_set_id", value.CapabilitySetId);
    }
}
