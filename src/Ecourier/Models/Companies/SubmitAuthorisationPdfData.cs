namespace Ecourier;

/// <summary>A signed authorisation agreement to upload for a company, in the custom signing flow.</summary>
public sealed record SubmitAuthorisationPdfData
{
    /// <summary>The signed authorisation agreement, as a PDF up to 1 MB.</summary>
    public required byte[] Pdf { get; init; }

    /// <summary>
    /// The signer's first name, last name, and job title. Each is required, and at most 255 characters.
    /// </summary>
    public required CompanyAuthorisationSignerData Signer { get; init; }
}

