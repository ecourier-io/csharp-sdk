namespace Ecourier;

/// <summary>Tax category of an invoice line.</summary>
public sealed record InvoiceTaxCategoryData
{
    /// <summary>Tax category code (UNCL 5305).</summary>
    public required TaxCategoryCode Code { get; init; }

    /// <summary>
    /// VAT rate percentage (decimal as string), from 0 to 100. Must be above 0 for S, AA, L and M, and 0 for the other
    /// categories.
    /// </summary>
    public string? Percent
    {
        get;
        init
        {
            field = value;
            HasPercent = true;
        }
    }

    internal bool HasPercent { get; private init; }

    /// <summary>Exemption reason. At most 500 characters.</summary>
    public string? ExemptionReason
    {
        get;
        init
        {
            field = value;
            HasExemptionReason = true;
        }
    }

    internal bool HasExemptionReason { get; private init; }

    /// <summary>
    /// Tax amount for this line in document currency (decimal as string). Not yet required, but new integrations should
    /// start sending it. Give it on every line or on none: once one line has it, the API answers 422
    /// (<see cref="ValidationException"/>) unless every line does. At most 50 characters.
    /// </summary>
    /// <remarks>Pattern: <c>^[+-]?(\d+(\.\d*)?|\.\d+)$</c>.</remarks>
    public string? TaxAmount
    {
        get;
        init
        {
            field = value;
            HasTaxAmount = true;
        }
    }

    internal bool HasTaxAmount { get; private init; }

    internal static void Write(ModelWriter json, InvoiceTaxCategoryData value)
    {
        json.Value("code", value.Code);
        json.When(value.HasPercent).String("percent", value.Percent);
        json.When(value.HasExemptionReason).String("exemption_reason", value.ExemptionReason);
        json.When(value.HasTaxAmount).String("tax_amount", value.TaxAmount);
    }
}
