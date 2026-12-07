namespace Ecourier;

/// <summary>A company's authorisation agreement.</summary>
public sealed record CompanyAuthorisationData
{
    /// <summary>
    /// Whether signing completion has been recorded, through eCourier or a signed PDF upload. Required for new
    /// participant creation; does not indicate staff review approval.
    /// </summary>
#pragma warning disable CA1720 // Signed describes the legal agreement.
    public required bool Signed { get; init; }
#pragma warning restore CA1720

    /// <summary>
    /// The URL to direct the customer to for signing. Present when the agreement is not yet signed; null once signed.
    /// </summary>
    public required string? SignUrl { get; init; }

    /// <summary>URL the signer is redirected to once signed. Null when the default confirmation page is used.</summary>
    public required string? RedirectUrl { get; init; }

    /// <summary>The person who signs (or signed) the authorisation agreement.</summary>
    public required CompanyAuthorisationSignerData Signer { get; init; }

    internal static CompanyAuthorisationData Read(ModelReader json) => new()
    {
        Signed = json.Boolean("signed"),
        SignUrl = json.OptionalString("sign_url"),
        RedirectUrl = json.OptionalString("redirect_url"),
        Signer = json.Object("signer", CompanyAuthorisationSignerData.Read),
    };
}
