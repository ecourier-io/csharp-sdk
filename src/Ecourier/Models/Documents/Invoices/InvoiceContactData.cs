namespace Ecourier;

/// <summary>Contact person of an invoice party.</summary>
public sealed record InvoiceContactData
{
    /// <summary>Contact name. At most 200 characters.</summary>
    public string? Name
    {
        get;
        init
        {
            field = value;
            HasName = true;
        }
    }

    internal bool HasName { get; private init; }

    /// <summary>Contact email. At most 200 characters.</summary>
    public string? Email
    {
        get;
        init
        {
            field = value;
            HasEmail = true;
        }
    }

    internal bool HasEmail { get; private init; }

    /// <summary>Contact phone. At most 50 characters.</summary>
    public string? Phone
    {
        get;
        init
        {
            field = value;
            HasPhone = true;
        }
    }

    internal bool HasPhone { get; private init; }

    internal static void Write(ModelWriter json, InvoiceContactData value)
    {
        json.When(value.HasName).String("name", value.Name);
        json.When(value.HasEmail).String("email", value.Email);
        json.When(value.HasPhone).String("phone", value.Phone);
    }
}
