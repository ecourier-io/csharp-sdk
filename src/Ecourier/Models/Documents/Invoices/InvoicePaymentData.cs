namespace Ecourier;

/// <summary>Payment information of an invoice or credit note.</summary>
public sealed record InvoicePaymentData
{
    /// <summary>Payment means entries (bank transfer, FIK/Giro, etc.).</summary>
    public IReadOnlyList<InvoicePaymentMeansData>? PaymentMeans
    {
        get;
        init
        {
            field = value;
            HasPaymentMeans = true;
        }
    }

    internal bool HasPaymentMeans { get; private init; }

    /// <summary>Payment terms note. At most 1000 characters.</summary>
    public string? PaymentTermsNote
    {
        get;
        init
        {
            field = value;
            HasPaymentTermsNote = true;
        }
    }

    internal bool HasPaymentTermsNote { get; private init; }

    internal static void Write(ModelWriter json, InvoicePaymentData value)
    {
        json.When(value.HasPaymentMeans).Objects("payment_means", value.PaymentMeans, InvoicePaymentMeansData.Write);
        json.When(value.HasPaymentTermsNote).String("payment_terms_note", value.PaymentTermsNote);
    }
}
