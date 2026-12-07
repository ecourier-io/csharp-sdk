using System.Globalization;

namespace Ecourier;

/// <summary>Register and manage network participants.</summary>
public sealed class ParticipantsResource
{
    private readonly HttpTransport transport;

    internal ParticipantsResource(HttpTransport transport) => this.transport = transport;

    /// <summary>
    /// Get a paginated list of participants for the authenticated team and mode. No request is made until a page or an
    /// item is asked for.
    /// </summary>
    /// <param name="companyId">Exact match on the owning company id.</param>
    /// <param name="scheme">Match any of the given participant identifier schemes.</param>
    /// <param name="channel">Match participants registered on any of the given channels.</param>
    /// <param name="perPage">How many results to return per page, from 1 to 100.</param>
    /// <returns>A paginator over the participants. It makes no request until it is used.</returns>
    public EcourierPaginator<ParticipantData> List(
        IReadOnlyList<string>? companyId = null,
        IReadOnlyList<IdentifierScheme>? scheme = null,
        IReadOnlyList<Channel>? channel = null,
        int perPage = 25)
    {
        transport.EnsureOpen();
        var query = new Query();
        query.Add("filter[company_id][]", companyId);
        query.Add("filter[scheme][]", scheme);
        query.Add("filter[channel][]", channel);
        query.Add("per_page", perPage.ToString(CultureInfo.InvariantCulture));
        return new EcourierPaginator<ParticipantData>(
            transport, query.Append("participants"), ParticipantData.Read);
    }

    /// <summary>Get all details about a given participant.</summary>
    /// <param name="participant">
    /// The participant's eCourier <c>Id</c>, as returned when it was created. Not its identifier on the network.
    /// </param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The participant.</returns>
    public Task<ParticipantData> FindAsync(
        string participant,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync(
            $"participants/{HttpTransport.Segment(participant)}", ParticipantData.Read, cancellationToken);

    /// <summary>
    /// Returns the HTTP response of <see cref="FindAsync"/>, which gets all details about a given participant.
    /// </summary>
    /// <param name="participant">
    /// The participant's eCourier <c>Id</c>, as returned when it was created. Not its identifier on the network.
    /// </param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The HTTP response of <see cref="FindAsync"/>. The caller disposes it.</returns>
    public Task<HttpResponseMessage> GetAsync(
        string participant,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync($"participants/{HttpTransport.Segment(participant)}", cancellationToken);

    /// <summary>Create a participant for a company and queue registration on one or more channels.</summary>
    /// <remarks>
    /// <para>
    /// The company's authorisation must be marked signed; otherwise this method throws
    /// <see cref="ValidationException"/> (422). A returned participant confirms creation in eCourier, not activation on
    /// the network. Check channel status in the portal.
    /// </para>
    /// <para>
    /// See <see href="https://docs.ecourier.io/documentation/customer-authorisation">Onboarding customers</see>.
    /// </para>
    /// </remarks>
    /// <param name="participant">The participant to create.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The participant that was created.</returns>
    public Task<ParticipantData> CreateAsync(
        CreateParticipantData participant,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(participant);
        return transport.JsonAsync(HttpMethod.Post, "participants", participant,
            CreateParticipantData.Write, ParticipantData.Read, cancellationToken, nameof(participant));
    }

    /// <summary>
    /// Update the channels and capability set a participant is registered with. Fields left unset are unchanged.
    /// </summary>
    /// <param name="participant">
    /// The participant's eCourier <c>Id</c>, as returned when it was created. Not its identifier on the network.
    /// </param>
    /// <param name="data">The channels and the capability set to register the participant with.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The participant, as it is after the update.</returns>
    public Task<ParticipantData> UpdateAsync(
        string participant,
        UpdateParticipantData data,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        return transport.JsonAsync(HttpMethod.Patch, $"participants/{HttpTransport.Segment(participant)}", data,
            UpdateParticipantData.Write, ParticipantData.Read, cancellationToken, nameof(data));
    }

    /// <summary>Remove a participant.</summary>
    /// <param name="participant">
    /// The participant's eCourier <c>Id</c>, as returned when it was created. Not its identifier on the network.
    /// </param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>A task that completes when the participant is removed.</returns>
    public Task DeleteAsync(
        string participant,
        CancellationToken cancellationToken = default) =>
        transport.DeleteAsync($"participants/{HttpTransport.Segment(participant)}", cancellationToken);
}
