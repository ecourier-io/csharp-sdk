namespace Ecourier;

/// <summary>Totals of an invoice or credit note, for control/validation.</summary>
public sealed record InvoiceTotalsData
{
    /// <summary>Subtotal amount (line extension total) in document currency. At most 50 characters.</summary>
    /// <remarks>Pattern: <c>^[+-]?(\d+(\.\d*)?|\.\d+)$</c>.</remarks>
    public required string SubtotalAmount { get; init; }

    /// <summary>Total tax amount in document currency. At most 50 characters.</summary>
    /// <remarks>Pattern: <c>^[+-]?(\d+(\.\d*)?|\.\d+)$</c>.</remarks>
    public required string TaxAmount { get; init; }

    /// <summary>Grand total amount (tax inclusive) in document currency. At most 50 characters.</summary>
    /// <remarks>Pattern: <c>^[+-]?(\d+(\.\d*)?|\.\d+)$</c>.</remarks>
    public required string TotalAmount { get; init; }

    internal static void Write(ModelWriter json, InvoiceTotalsData value)
    {
        json.String("subtotal_amount", value.SubtotalAmount);
        json.String("tax_amount", value.TaxAmount);
        json.String("total_amount", value.TotalAmount);
    }
}
