namespace Ecourier;

/// <summary>A payment means entry, with the payee account.</summary>
public sealed record InvoicePaymentMeansData
{
    /// <summary>
    /// Payment means identifier (sequence number). Peppol discourages it, so leave it unset on Peppol unless your
    /// recipient needs it. On NemHandel, set it when there is more than one payment means. At most 100.
    /// </summary>
    public int? Id
    {
        get;
        init
        {
            field = value;
            HasId = true;
        }
    }

    internal bool HasId { get; private init; }

    /// <summary>
    /// Payment means code (UNCL 4461). Some networks and countries only accept certain codes. If the code isn't
    /// accepted for this supplier, customer and channel, the API rejects it and suggests one that is.
    /// </summary>
    public required PaymentMeansCode Code { get; init; }

    /// <summary>Payee account details.</summary>
    public required InvoicePaymentAccountData Account { get; init; }

    /// <summary>
    /// Remittance information / payment reference text. At most 200 characters, and at most 20 characters for
    /// <c>DK:BBAN</c> accounts on NemHandel.
    /// </summary>
    public string? RemittanceText
    {
        get;
        init
        {
            field = value;
            HasRemittanceText = true;
        }
    }

    internal bool HasRemittanceText { get; private init; }

    internal static void Write(ModelWriter json, InvoicePaymentMeansData value)
    {
        json.When(value.HasId).Integer("id", value.Id);
        json.Value("code", value.Code);
        json.Object("account", value.Account, InvoicePaymentAccountData.Write);
        json.When(value.HasRemittanceText).String("remittance_text", value.RemittanceText);
    }
}
