namespace Ecourier;

/// <summary>All details about a company. A company is a legal entity that can have multiple participants.</summary>
public sealed record CompanyData
{
    /// <summary>Unique identifier of the company.</summary>
    public required string Id { get; init; }

    /// <summary>Legal name of the company.</summary>
    public required string Name { get; init; }

    /// <summary>Whether this is a live or test-mode company.</summary>
    public required Mode Mode { get; init; }

    /// <summary>Registration number of the company.</summary>
    public required string CompanyNo { get; init; }

    /// <summary>When the company was created, in UTC with whole seconds.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the company was last updated, in UTC with whole seconds.</summary>
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>Country of registration for the company, as an ISO 3166-1 alpha-2 code.</summary>
    public required string Country { get; init; }

    /// <summary>The company's authorisation agreement, if one has been created.</summary>
    public required CompanyAuthorisationData? Authorisation { get; init; }

    /// <summary>Participants registered for this company.</summary>
    public required IReadOnlyList<CompanyParticipantData> Participants { get; init; }

    /// <summary>URL to open this company in the eCourier web portal.</summary>
    public required string WebUrl { get; init; }

    internal static CompanyData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Name = json.String("name"),
        Mode = json.Value("mode", static value => new Mode(value)),
        CompanyNo = json.String("company_no"),
        CreatedAt = json.Timestamp("created_at"),
        UpdatedAt = json.Timestamp("updated_at"),
        Country = json.String("country"),
        Authorisation = json.OptionalObject("authorisation", CompanyAuthorisationData.Read),
        Participants = json.Objects("participants", CompanyParticipantData.Read),
        WebUrl = json.String("web_url"),
    };
}
