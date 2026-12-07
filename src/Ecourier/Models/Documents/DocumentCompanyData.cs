namespace Ecourier;

/// <summary>The company associated with a document, either as a sender or recipient.</summary>
public sealed record DocumentCompanyData
{
    /// <summary>ID of the company in eCourier.</summary>
    public required string Id { get; init; }

    /// <summary>Name of the company.</summary>
    public required string Name { get; init; }

    internal static DocumentCompanyData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Name = json.String("name"),
    };
}
