namespace Ecourier;

/// <summary>An issue found when a document was validated.</summary>
public sealed record DocumentValidationIssueData
{
    /// <summary>Machine-readable code for the failed rule, when available.</summary>
    public required string? Code { get; init; }

    /// <summary>Human-readable description of the validation issue.</summary>
    public required string Message { get; init; }

    /// <summary>
    /// Location of the issue within the document, when available. Either an XPath (for schematron rule violations) or a
    /// line number, for example "Line 3" (for XML schema/XSD errors).
    /// </summary>
    public required string? Location { get; init; }

    internal static DocumentValidationIssueData Read(ModelReader json) => new()
    {
        Code = json.OptionalString("code"),
        Message = json.String("message"),
        Location = json.OptionalString("location"),
    };
}
