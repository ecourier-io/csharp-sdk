namespace Ecourier;

/// <summary>Document type accepted by <see cref="DocumentsResource.SendJsonAsync"/>.</summary>
public readonly record struct InvoiceDocumentType
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public InvoiceDocumentType(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>An invoice.</summary>
    public static InvoiceDocumentType Invoice => new("Invoice");

    /// <summary>A credit note.</summary>
    public static InvoiceDocumentType CreditNote => new("CreditNote");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

