namespace Ecourier;

/// <summary>A reference to an earlier invoice.</summary>
public sealed record InvoiceDocumentReferenceData
{
    /// <summary>Number of the earlier invoice. At most 100 characters.</summary>
    public required string Id { get; init; }

    /// <summary>Issue date of the earlier invoice.</summary>
    public DateOnly? IssueDate
    {
        get;
        init
        {
            field = value;
            HasIssueDate = true;
        }
    }

    internal bool HasIssueDate { get; private init; }

    internal static void Write(ModelWriter json, InvoiceDocumentReferenceData value)
    {
        json.String("id", value.Id);
        json.When(value.HasIssueDate).Date("issue_date", value.IssueDate);
    }
}
