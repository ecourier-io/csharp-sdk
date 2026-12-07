namespace Ecourier;

/// <summary>A line of an invoice or credit note.</summary>
public sealed record InvoiceLineData
{
    /// <summary>Line identifier. At most 100 characters.</summary>
    public required string Id { get; init; }

    /// <summary>Line item name. At most 200 characters.</summary>
    public required string Name { get; init; }

    /// <summary>Line item description. At most 1000 characters.</summary>
    public string? Description
    {
        get;
        init
        {
            field = value;
            HasDescription = true;
        }
    }

    internal bool HasDescription { get; private init; }

    /// <summary>Quantity (decimal as string). At most 50 characters.</summary>
    /// <remarks>Pattern: <c>^[+-]?(\d+(\.\d*)?|\.\d+)$</c>.</remarks>
    public string? Quantity
    {
        get;
        init
        {
            field = value;
            HasQuantity = true;
        }
    }

    internal bool HasQuantity { get; private init; }

    /// <summary>UN/ECE unit code. At most 10 characters. The API uses <c>C62</c> when it is not set.</summary>
    [System.Diagnostics.CodeAnalysis.DisallowNull]
    public string? UnitCode
    {
        get;
        init
        {
            field = value;
            HasUnitCode = true;
        }
    }

    internal bool HasUnitCode { get; private init; }

    /// <summary>Unit price (excl. tax) in document currency (decimal as string). At most 50 characters.</summary>
    /// <remarks>Pattern: <c>^[+-]?(\d+(\.\d*)?|\.\d+)$</c>.</remarks>
    public string? UnitPrice
    {
        get;
        init
        {
            field = value;
            HasUnitPrice = true;
        }
    }

    internal bool HasUnitPrice { get; private init; }

    /// <summary>Line total (excl. tax) in document currency (decimal as string). At most 50 characters.</summary>
    /// <remarks>Pattern: <c>^[+-]?(\d+(\.\d*)?|\.\d+)$</c>.</remarks>
    public string? LineTotal
    {
        get;
        init
        {
            field = value;
            HasLineTotal = true;
        }
    }

    internal bool HasLineTotal { get; private init; }

    /// <summary>Tax category.</summary>
    public InvoiceTaxCategoryData? TaxCategory
    {
        get;
        init
        {
            field = value;
            HasTaxCategory = true;
        }
    }

    internal bool HasTaxCategory { get; private init; }

    /// <summary>Standard item identifier (GTIN, 8, 12, 13 or 14 digits).</summary>
    /// <remarks>Pattern: <c>^(\d{8}|\d{12,14})$</c>.</remarks>
    public string? ItemId
    {
        get;
        init
        {
            field = value;
            HasItemId = true;
        }
    }

    internal bool HasItemId { get; private init; }

    /// <summary>Seller's item identifier. At most 100 characters.</summary>
    public string? SellersItemId
    {
        get;
        init
        {
            field = value;
            HasSellersItemId = true;
        }
    }

    internal bool HasSellersItemId { get; private init; }

    /// <summary>Buyer's item identifier. At most 100 characters.</summary>
    public string? BuyersItemId
    {
        get;
        init
        {
            field = value;
            HasBuyersItemId = true;
        }
    }

    internal bool HasBuyersItemId { get; private init; }

    internal static void Write(ModelWriter json, InvoiceLineData value)
    {
        json.String("id", value.Id);
        json.String("name", value.Name);
        json.When(value.HasDescription).String("description", value.Description);
        json.When(value.HasQuantity).String("quantity", value.Quantity);
        json.When(value.HasUnitCode).String("unit_code", value.UnitCode);
        json.When(value.HasUnitPrice).String("unit_price", value.UnitPrice);
        json.When(value.HasLineTotal).String("line_total", value.LineTotal);
        json.When(value.HasTaxCategory).Object("tax_category", value.TaxCategory, InvoiceTaxCategoryData.Write);
        json.When(value.HasItemId).String("item_id", value.ItemId);
        json.When(value.HasSellersItemId).String("sellers_item_id", value.SellersItemId);
        json.When(value.HasBuyersItemId).String("buyers_item_id", value.BuyersItemId);
    }
}
