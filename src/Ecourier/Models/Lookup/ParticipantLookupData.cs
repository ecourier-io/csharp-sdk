namespace Ecourier;

/// <summary>A participant as a network's registry has it.</summary>
public sealed record ParticipantLookupData
{
    /// <summary>The channel the participant was looked up on.</summary>
    public required Channel Channel { get; init; }

    /// <summary>Whether the lookup was performed against the live or test network.</summary>
    public required Mode Mode { get; init; }

    /// <summary>The registered legal name of the participant.</summary>
    public required string EntityName { get; init; }

    /// <summary>The country the participant is registered in, when known, as an ISO 3166-1 alpha-2 code.</summary>
    public required string? Country { get; init; }

    /// <summary>The date the participant was registered, in YYYY-MM-DD format.</summary>
    public required string RegistrationDate { get; init; }

    /// <summary>The participant's organisation registration number.</summary>
    public required string OrgNo { get; init; }

    /// <summary>Link to the network's registry with details of the participant.</summary>
    public required string RegistryUrl { get; init; }

    internal static ParticipantLookupData Read(ModelReader json) => new()
    {
        Channel = json.Value("channel", static value => new Channel(value)),
        Mode = json.Value("mode", static value => new Mode(value)),
        EntityName = json.String("entityName"),
        Country = json.OptionalString("country"),
        RegistrationDate = json.String("registrationDate"),
        OrgNo = json.String("orgNo"),
        RegistryUrl = json.String("registryUrl"),
    };
}
