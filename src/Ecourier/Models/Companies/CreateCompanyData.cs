namespace Ecourier;

/// <summary>The company to create.</summary>
public sealed record CreateCompanyData
{
    /// <summary>Legal name of the company. At most 255 characters.</summary>
    public required string Name { get; init; }

    /// <summary>Country of registration for the company, as an ISO 3166-1 alpha-2 code.</summary>
    /// <remarks>The API does not accept every country.</remarks>
    public required string Country { get; init; }

    /// <summary>Registration number of the company. At most 255 characters.</summary>
    public required string CompanyNo { get; init; }

    /// <summary>
    /// Information about the company's signer. Required in the standard signing flow. Optional where the custom signing
    /// flow or the intermediary flow is enabled for your team.
    /// </summary>
    public CompanyAuthorisationSignerData? Signer
    {
        get;
        init
        {
            field = value;
            HasSigner = true;
        }
    }

    internal bool HasSigner { get; private init; }

    /// <summary>
    /// HTTPS URL the signer is redirected to once the authorisation agreement has been signed. If it is not set, the
    /// signer is shown the default eCourier confirmation page. At most 2048 characters.
    /// </summary>
    public string? RedirectUrl
    {
        get;
        init
        {
            field = value;
            HasRedirectUrl = true;
        }
    }

    internal bool HasRedirectUrl { get; private init; }

    internal static void Write(ModelWriter json, CreateCompanyData value)
    {
        json.String("name", value.Name);
        json.String("country", value.Country);
        json.String("company_no", value.CompanyNo);
        json.When(value.HasSigner).Object("signer", value.Signer, CompanyAuthorisationSignerData.Write);
        json.When(value.HasRedirectUrl).String("redirect_url", value.RedirectUrl);
    }
}
