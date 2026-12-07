namespace Ecourier;

/// <summary>
/// Canonical invoice/credit note document, as <see cref="DocumentsResource.SendJsonAsync"/> sends it.
/// </summary>
public sealed record InvoiceDocumentData
{
    /// <summary>Document type.</summary>
    public required InvoiceDocumentType Type { get; init; }

    /// <summary>Invoice or credit note number. At most 30 characters.</summary>
    public required string Id { get; init; }

    /// <summary>
    /// UUID of the document. On NemHandel it is written to the document XML and returned as <c>Ubl.Uuid</c> of the
    /// document, and one is generated when it is not set. Ignored for Peppol. It does not prevent duplicates: sending
    /// the same UUID twice delivers two documents.
    /// </summary>
    public string? Uuid
    {
        get;
        init
        {
            field = value;
            HasUuid = true;
        }
    }

    internal bool HasUuid { get; private init; }

    /// <summary>Issue date.</summary>
    public required DateOnly IssueDate { get; init; }

    /// <summary>Due date.</summary>
    public DateOnly? DueDate
    {
        get;
        init
        {
            field = value;
            HasDueDate = true;
        }
    }

    internal bool HasDueDate { get; private init; }

    /// <summary>
    /// References to earlier invoices. On a credit note: the invoices it credits. Each one is written to the document
    /// XML as a <c>BillingReference</c>.
    /// </summary>
    public IReadOnlyList<InvoiceDocumentReferenceData>? InvoiceDocumentReferences
    {
        get;
        init
        {
            field = value;
            HasInvoiceDocumentReferences = true;
        }
    }

    internal bool HasInvoiceDocumentReferences { get; private init; }

    /// <summary>Order reference (typically the buyer's purchase order number). At most 100 characters.</summary>
    public string? OrderReference
    {
        get;
        init
        {
            field = value;
            HasOrderReference = true;
        }
    }

    internal bool HasOrderReference { get; private init; }

    /// <summary>Document currency.</summary>
    public required Currency Currency { get; init; }

    /// <summary>Seller/supplier party.</summary>
    public required InvoicePartyData Supplier { get; init; }

    /// <summary>Buyer/customer party.</summary>
    public required InvoicePartyData Customer { get; init; }

    /// <summary>Invoice lines. At least one.</summary>
    public required IReadOnlyList<InvoiceLineData> Lines { get; init; }

    /// <summary>Payment information.</summary>
    [System.Diagnostics.CodeAnalysis.DisallowNull]
    public InvoicePaymentData? Payment
    {
        get;
        init
        {
            field = value;
            HasPayment = true;
        }
    }

    internal bool HasPayment { get; private init; }

    /// <summary>Totals for control/validation.</summary>
    public required InvoiceTotalsData Totals { get; init; }

    internal static void Write(ModelWriter json, InvoiceDocumentData value)
    {
        json.Value("type", value.Type);
        json.String("id", value.Id);
        json.When(value.HasUuid).String("uuid", value.Uuid);
        json.Date("issue_date", value.IssueDate);
        json.When(value.HasDueDate).Date("due_date", value.DueDate);
        json.When(value.HasInvoiceDocumentReferences).Objects(
            "invoice_document_references", value.InvoiceDocumentReferences, InvoiceDocumentReferenceData.Write);
        json.When(value.HasOrderReference).String("order_reference", value.OrderReference);
        json.Value("currency", value.Currency);
        json.Object("supplier", value.Supplier, InvoicePartyData.Write);
        json.Object("customer", value.Customer, InvoicePartyData.Write);
        json.Objects("lines", value.Lines, InvoiceLineData.Write);
        json.When(value.HasPayment).Object("payment", value.Payment, InvoicePaymentData.Write);
        json.Object("totals", value.Totals, InvoiceTotalsData.Write);
    }
}
