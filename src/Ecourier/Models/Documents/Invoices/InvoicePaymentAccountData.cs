namespace Ecourier;

/// <summary>Payee account details.</summary>
public sealed record InvoicePaymentAccountData
{
    /// <summary>Account identifier (e.g. IBAN, BBAN). At most 100 characters.</summary>
    public required string Id { get; init; }

    /// <summary>Account scheme identifier.</summary>
    public required AccountSchemeId Scheme { get; init; }

    /// <summary>
    /// The BIC for IBAN accounts, or the 4-digit registration number for <c>DK:BBAN</c>. At most 100 characters.
    /// </summary>
    public string? BankId
    {
        get;
        init
        {
            field = value;
            HasBankId = true;
        }
    }

    internal bool HasBankId { get; private init; }

    /// <summary>Bank name. At most 200 characters.</summary>
    public string? BankName
    {
        get;
        init
        {
            field = value;
            HasBankName = true;
        }
    }

    internal bool HasBankName { get; private init; }

    internal static void Write(ModelWriter json, InvoicePaymentAccountData value)
    {
        json.String("id", value.Id);
        json.Value("scheme", value.Scheme);
        json.When(value.HasBankId).String("bank_id", value.BankId);
        json.When(value.HasBankName).String("bank_name", value.BankName);
    }
}
