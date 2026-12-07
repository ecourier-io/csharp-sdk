namespace Ecourier;

/// <summary>A company in a list of companies.</summary>
public sealed record CompanyListItemData
{
    /// <summary>Unique identifier of the company.</summary>
    public required string Id { get; init; }

    /// <summary>Legal name of the company.</summary>
    public required string Name { get; init; }

    /// <summary>Country of registration for the company, as an ISO 3166-1 alpha-2 code.</summary>
    public required string Country { get; init; }

    /// <summary>Registration number of the company.</summary>
    public required string CompanyNo { get; init; }

    /// <summary>URL to open this company in the eCourier web portal.</summary>
    public required string WebUrl { get; init; }

    internal static CompanyListItemData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Name = json.String("name"),
        Country = json.String("country"),
        CompanyNo = json.String("company_no"),
        WebUrl = json.String("web_url"),
    };
}
