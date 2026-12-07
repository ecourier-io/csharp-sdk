using System.Globalization;

namespace Ecourier;

/// <summary>Manage companies and their authorisations.</summary>
public sealed class CompaniesResource
{
    private readonly HttpTransport transport;

    internal CompaniesResource(HttpTransport transport) => this.transport = transport;

    /// <summary>
    /// Get a paginated list of companies for the authenticated team and mode. Results are ordered by company name
    /// (A–Z). No request is made until a page or an item is asked for.
    /// </summary>
    /// <param name="channel">Match companies with a participant on any of the given channels.</param>
    /// <param name="companyNo">Exact match on company number.</param>
    /// <param name="country">Match any of the given countries, as ISO 3166-1 alpha-2 codes.</param>
    /// <param name="name">Partial match on company name.</param>
    /// <param name="signed">Whether the authorisation is signed.</param>
    /// <param name="perPage">How many results to return per page, from 1 to 100.</param>
    /// <returns>A paginator over the companies. It makes no request until it is used.</returns>
    public EcourierPaginator<CompanyListItemData> List(
        IReadOnlyList<Channel>? channel = null,
        IReadOnlyList<string>? companyNo = null,
        IReadOnlyList<string>? country = null,
        IReadOnlyList<string>? name = null,
#pragma warning disable CA1720 // Signed selects the authorisation state.
        bool? signed = null,
#pragma warning restore CA1720
        int perPage = 25)
    {
        transport.EnsureOpen();
        var query = new Query();
        query.Add("filter[channel][]", channel);
        query.Add("filter[company_no][]", companyNo);
        query.Add("filter[country][]", country);
        query.Add("filter[name][]", name);
        query.Add("filter[signed]", signed?.ToString().ToLowerInvariant());
        query.Add("per_page", perPage.ToString(CultureInfo.InvariantCulture));
        return new EcourierPaginator<CompanyListItemData>(
            transport, query.Append("companies"), CompanyListItemData.Read);
    }

    /// <summary>Get all details about a given company.</summary>
    /// <param name="company">The company ID.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The company.</returns>
    public Task<CompanyData> FindAsync(
        string company,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync($"companies/{HttpTransport.Segment(company)}", CompanyData.Read, cancellationToken);

    /// <summary>
    /// Returns the HTTP response of <see cref="FindAsync"/>, which gets all details about a given company.
    /// </summary>
    /// <param name="company">The company ID.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The HTTP response of <see cref="FindAsync"/>. The caller disposes it.</returns>
    public Task<HttpResponseMessage> GetAsync(
        string company,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync($"companies/{HttpTransport.Segment(company)}", cancellationToken);

    /// <summary>Create a company and prepare its authorisation agreement for signing.</summary>
    /// <remarks>
    /// <para>
    /// In the standard signing flow, provide signer details and direct the customer to <c>Authorisation.SignUrl</c>.
    /// Wait for <c>Authorisation.Signed</c> to become true before creating participants.
    /// </para>
    /// <para>
    /// In the custom signing flow, signer details are optional here and no agreement is created. Upload the signed PDF
    /// separately for that company, with <see cref="SubmitAuthorisationPdfAsync"/>.
    /// </para>
    /// <para>
    /// In the intermediary flow, signer details are optional here, no agreement is created, and participants can be
    /// created as soon as the company exists.
    /// </para>
    /// <para>
    /// See <see href="https://docs.ecourier.io/documentation/customer-authorisation">Onboarding customers</see>.
    /// </para>
    /// </remarks>
    /// <param name="company">The company to create.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The company that was created.</returns>
    public Task<CompanyData> CreateAsync(
        CreateCompanyData company,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(company);
        return transport.JsonAsync(HttpMethod.Post, "companies", company,
            CreateCompanyData.Write, CompanyData.Read, cancellationToken, nameof(company));
    }

    /// <summary>Update the name of an existing company.</summary>
    /// <param name="company">The company ID.</param>
    /// <param name="data">The new name.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The company, with its new name.</returns>
    public Task<CompanyData> UpdateAsync(
        string company,
        UpdateCompanyData data,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        return transport.JsonAsync(HttpMethod.Patch, $"companies/{HttpTransport.Segment(company)}", data,
            UpdateCompanyData.Write, CompanyData.Read, cancellationToken, nameof(data));
    }

    /// <summary>
    /// Upload a pre-signed authorisation PDF for a company. For the custom signing flow, where you collect each
    /// customer's signed authorisation yourself.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The PDF must be no larger than 1 MB, and the signer's first name, last name, and title are given with it. A
    /// successful upload marks the authorisation signed while staff review remains pending; participant creation can
    /// then be requested. File validation does not verify the signature or agreement wording.
    /// </para>
    /// <para>
    /// Throws <see cref="ValidationException"/> (422) if an authorisation already exists; existing agreements cannot be
    /// replaced here.
    /// </para>
    /// <para>
    /// This method is only available for teams with a Custom Signing Agreement. Please contact us if you require this
    /// feature.
    /// </para>
    /// <para>
    /// See <see href="https://docs.ecourier.io/documentation/customer-authorisation">Onboarding customers</see>.
    /// </para>
    /// </remarks>
    /// <param name="company">The company ID.</param>
    /// <param name="data">The signed PDF and its signer.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The company, with its authorisation marked signed.</returns>
    public Task<CompanyData> SubmitAuthorisationPdfAsync(
        string company,
        SubmitAuthorisationPdfData data,
        CancellationToken cancellationToken = default)
    {
        var path = $"companies/{HttpTransport.Segment(company)}/authorisation/pdf";
        ArgumentNullException.ThrowIfNull(data);
        var signer = Set(data.Signer, "data.Signer");
        var text = new RequestText("data.Signer");
        var fields = new Dictionary<string, string>
        {
            ["signer[first_name]"] = text.Required(nameof(signer.FirstName), signer.FirstName),
            ["signer[last_name]"] = text.Required(nameof(signer.LastName), signer.LastName),
            ["signer[title]"] = text.Required(nameof(signer.Title), signer.Title),
        };
        return transport.FormAsync(path, Set(data.Pdf, "data.Pdf"), fields, CompanyData.Read, cancellationToken);
    }

    // A form has no null to send, as JSON has, so a part of the form that is null is refused here.
    private static T Set<T>(T? value, string name)
        where T : class => value ?? throw new ArgumentNullException(name);

    /// <summary>
    /// Soft-delete a company and its child companies. Fails when any company in the tree has participants.
    /// </summary>
    /// <param name="company">The company ID.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>A task that completes when the company is deleted.</returns>
    /// <exception cref="ValidationException">The company still has participants, so it can not be deleted.</exception>
    public Task DeleteAsync(
        string company,
        CancellationToken cancellationToken = default) =>
        transport.DeleteAsync($"companies/{HttpTransport.Segment(company)}", cancellationToken);
}
