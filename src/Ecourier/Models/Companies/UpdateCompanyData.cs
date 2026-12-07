namespace Ecourier;

/// <summary>The change to a company: its name.</summary>
public sealed record UpdateCompanyData
{
    /// <summary>Legal name of the company. At most 255 characters.</summary>
    public required string Name { get; init; }

    internal static void Write(ModelWriter json, UpdateCompanyData value)
    {
        json.String("name", value.Name);
    }
}
