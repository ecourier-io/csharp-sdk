namespace Ecourier;

/// <summary>Look up a participant in a network registry.</summary>
public sealed class LookupResource
{
    private readonly HttpTransport transport;

    internal LookupResource(HttpTransport transport) => this.transport = transport;

    /// <summary>
    /// Lookup a participant by channel, scheme, and ID: its business card from the network's directory, and the
    /// document types and profiles it can receive.
    /// </summary>
    /// <remarks>
    /// A participant can be registered on the network without a business card, in which case the business card
    /// fields are null.
    /// </remarks>
    /// <param name="channel">The channel to look the participant up on.</param>
    /// <param name="scheme">The participant scheme ID.</param>
    /// <param name="participantId">The participant's identifier in the given scheme (without scheme prefix).</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The participant, as it was found on the network.</returns>
    /// <exception cref="NotFoundException">The participant is not registered on the network.</exception>
    /// <exception cref="FailedDependencyException">
    /// The network's lookup service could not be reached, or gave an invalid answer. Try again later.
    /// </exception>
    public Task<ParticipantLookupData> FindParticipantAsync(
        Channel channel,
        IdentifierScheme scheme,
        string participantId,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync(Request(channel, scheme, participantId), ParticipantLookupData.Read, cancellationToken);

    /// <summary>
    /// Returns the HTTP response of <see cref="FindParticipantAsync"/>, which looks up a participant by channel,
    /// scheme, and ID.
    /// </summary>
    /// <param name="channel">The channel to look the participant up on.</param>
    /// <param name="scheme">The participant scheme ID.</param>
    /// <param name="participantId">The participant's identifier in the given scheme (without scheme prefix).</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The HTTP response of <see cref="FindParticipantAsync"/>. The caller disposes it.</returns>
    public Task<HttpResponseMessage> GetAsync(
        Channel channel,
        IdentifierScheme scheme,
        string participantId,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync(Request(channel, scheme, participantId), cancellationToken);

    private static string Request(Channel channel, IdentifierScheme scheme, string participantId)
    {
        var network = HttpTransport.Segment(channel.ToString(), nameof(channel));
        var address = HttpTransport.Segment(scheme.ToString(), nameof(scheme));
        return $"lookup/participants/{network}/{address}/{HttpTransport.Segment(participantId)}";
    }
}
