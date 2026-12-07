namespace Ecourier;

/// <summary>Validation errors and warnings found for a document.</summary>
public sealed record DocumentValidationData
{
    /// <summary>Critical issues that caused the document to fail validation.</summary>
    public required IReadOnlyList<DocumentValidationIssueData> Errors { get; init; }

    /// <summary>Non-critical issues found during validation.</summary>
    public required IReadOnlyList<DocumentValidationIssueData> Warnings { get; init; }

    internal static DocumentValidationData Read(ModelReader json) => new()
    {
        Errors = json.Objects("errors", DocumentValidationIssueData.Read),
        Warnings = json.Objects("warnings", DocumentValidationIssueData.Read),
    };
}
