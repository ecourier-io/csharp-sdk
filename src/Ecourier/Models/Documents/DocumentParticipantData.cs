namespace Ecourier;

/// <summary>The sending or receiving party (participant) of a document, as routed on the network.</summary>
public sealed record DocumentParticipantData
{
    /// <summary>The scheme and identifier combined into a single ICD-prefixed identifier.</summary>
    public required string FullIdentifier { get; init; }

    /// <summary>Participant identifier scheme code (for example GLN, DK:CVR).</summary>
    public required IdentifierScheme Scheme { get; init; }

    /// <summary>The ICD code for the scheme, used in Peppol-style actor identifiers.</summary>
    public required string SchemeIcd { get; init; }

    /// <summary>Participant identifier in the given scheme (without scheme prefix).</summary>
    public required string Identifier { get; init; }

    internal static DocumentParticipantData Read(ModelReader json) => new()
    {
        FullIdentifier = json.String("full_identifier"),
        Scheme = json.Value("scheme", static value => new IdentifierScheme(value)),
        SchemeIcd = json.String("scheme_icd"),
        Identifier = json.String("identifier"),
    };
}
