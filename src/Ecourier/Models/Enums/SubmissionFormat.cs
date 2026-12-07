namespace Ecourier;

/// <summary>The format a document was originally submitted in: XML or JSON.</summary>
public readonly record struct SubmissionFormat
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public SubmissionFormat(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>This document was submitted as XML.</summary>
    public static SubmissionFormat XML => new("XML");

    /// <summary>This document was submitted as JSON and converted to XML.</summary>
    public static SubmissionFormat JSON => new("JSON");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

