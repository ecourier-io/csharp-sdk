namespace Ecourier;

/// <summary>
/// Document type, for example Invoice or CreditNote. It is the root element of the document's UBL XML.
/// </summary>
public readonly record struct DocumentType
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public DocumentType(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>A response to a document, such as one that accepts or rejects an invoice.</summary>
    public static DocumentType ApplicationResponse => new("ApplicationResponse");

    /// <summary>Catalogue.</summary>
    public static DocumentType Catalogue => new("Catalogue");

    /// <summary>Catalogue deletion.</summary>
    public static DocumentType CatalogueDeletion => new("CatalogueDeletion");

    /// <summary>Catalogue item specification update.</summary>
    public static DocumentType CatalogueItemSpecificationUpdate => new("CatalogueItemSpecificationUpdate");

    /// <summary>Catalogue pricing update.</summary>
    public static DocumentType CataloguePricingUpdate => new("CataloguePricingUpdate");

    /// <summary>Catalogue request.</summary>
    public static DocumentType CatalogueRequest => new("CatalogueRequest");

    /// <summary>A credit note.</summary>
    public static DocumentType CreditNote => new("CreditNote");

    /// <summary>An invoice.</summary>
    public static DocumentType Invoice => new("Invoice");

    /// <summary>An order.</summary>
    public static DocumentType Order => new("Order");

    /// <summary>An order cancellation.</summary>
    public static DocumentType OrderCancellation => new("OrderCancellation");

    /// <summary>An order change.</summary>
    public static DocumentType OrderChange => new("OrderChange");

    /// <summary>An order response, which answers an order line by line.</summary>
    public static DocumentType OrderResponse => new("OrderResponse");

    /// <summary>A simple order response, which accepts or rejects an order as a whole.</summary>
    public static DocumentType OrderResponseSimple => new("OrderResponseSimple");

    /// <summary>A reminder.</summary>
    public static DocumentType Reminder => new("Reminder");

    /// <summary>Statement.</summary>
    public static DocumentType Statement => new("Statement");

    /// <summary>Utility statement.</summary>
    public static DocumentType UtilityStatement => new("UtilityStatement");

    /// <summary>A document of another type.</summary>
    public static DocumentType Other => new("Other");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

