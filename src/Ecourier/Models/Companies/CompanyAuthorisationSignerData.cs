namespace Ecourier;

/// <summary>The person who signs (or signed) a company's authorisation agreement.</summary>
public sealed record CompanyAuthorisationSignerData
{
    /// <summary>The signer's first name. At most 255 characters in a request.</summary>
    public required string FirstName { get; init; }

    /// <summary>The signer's last name. At most 255 characters in a request.</summary>
    public required string LastName { get; init; }

    /// <summary>The signer's job title. At most 255 characters in a request.</summary>
    public required string Title { get; init; }

    internal static CompanyAuthorisationSignerData Read(ModelReader json) => new()
    {
        FirstName = json.String("first_name"),
        LastName = json.String("last_name"),
        Title = json.String("title"),
    };

    internal static void Write(ModelWriter json, CompanyAuthorisationSignerData value)
    {
        json.String("first_name", value.FirstName);
        json.String("last_name", value.LastName);
        json.String("title", value.Title);
    }
}
