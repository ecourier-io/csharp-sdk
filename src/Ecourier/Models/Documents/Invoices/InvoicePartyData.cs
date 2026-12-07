namespace Ecourier;

/// <summary>A party of an invoice or credit note: its supplier or its customer.</summary>
public sealed record InvoicePartyData
{
    /// <summary>Participant identifier used for network addressing (sender/recipient).</summary>
    public required ParticipantIdentifier Participant { get; init; }

    /// <summary>Legal name. At most 200 characters.</summary>
    public required string Name { get; init; }

    /// <summary>Simplified address.</summary>
    public required SimplifiedAddressData SimplifiedAddress { get; init; }

    /// <summary>Company registration number. At most 50 characters.</summary>
    public string? RegistrationNumber
    {
        get;
        init
        {
            field = value;
            HasRegistrationNumber = true;
        }
    }

    internal bool HasRegistrationNumber { get; private init; }

    /// <summary>VAT identifier. At most 50 characters.</summary>
    public string? VatId
    {
        get;
        init
        {
            field = value;
            HasVatId = true;
        }
    }

    internal bool HasVatId { get; private init; }

    /// <summary>Contact person.</summary>
    public InvoiceContactData? Contact
    {
        get;
        init
        {
            field = value;
            HasContact = true;
        }
    }

    internal bool HasContact { get; private init; }

    internal static void Write(ModelWriter json, InvoicePartyData value)
    {
        json.Object("participant", value.Participant, ParticipantIdentifier.Write);
        json.String("name", value.Name);
        json.Object("simplified_address", value.SimplifiedAddress, SimplifiedAddressData.Write);
        json.When(value.HasRegistrationNumber).String("registration_number", value.RegistrationNumber);
        json.When(value.HasVatId).String("vat_id", value.VatId);
        json.When(value.HasContact).Object("contact", value.Contact, InvoiceContactData.Write);
    }
}
