namespace Ecourier;

/// <summary>Simplified address of an invoice party.</summary>
public sealed record SimplifiedAddressData
{
    /// <summary>Street + number, or a single address line. At most 200 characters.</summary>
    public required string StreetName { get; init; }

    /// <summary>City. At most 100 characters.</summary>
    public required string City { get; init; }

    /// <summary>Postal code. At most 20 characters.</summary>
    public required string PostalCode { get; init; }

    /// <summary>Country (ISO 3166-1 alpha-2).</summary>
    public required string Country { get; init; }

    internal static void Write(ModelWriter json, SimplifiedAddressData value)
    {
        json.String("street_name", value.StreetName);
        json.String("city", value.City);
        json.String("postal_code", value.PostalCode);
        json.String("country", value.Country);
    }
}
