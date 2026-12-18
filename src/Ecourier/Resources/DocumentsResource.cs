using System.Globalization;

namespace Ecourier;

/// <summary>Send, retrieve and acknowledge business documents.</summary>
public sealed class DocumentsResource
{
    private readonly HttpTransport transport;

    internal DocumentsResource(HttpTransport transport) => this.transport = transport;

    /// <summary>
    /// Get a paginated list of documents for the authenticated team and mode. This includes both sent and received
    /// documents. Results are ordered by creation time (newest first). No request is made until a page or an item is
    /// asked for.
    /// </summary>
    /// <param name="status">Match any of the given document statuses.</param>
    /// <param name="channel">Match any of the given channels.</param>
    /// <param name="companyId">Exact match on company ID.</param>
    /// <param name="direction">Match any of the given directions.</param>
    /// <param name="perPage">How many results to return per page, from 1 to 100.</param>
    /// <param name="type">Business document types to include.</param>
    /// <param name="ublId">Exact business document numbers.</param>
    /// <param name="ublUuid">Exact business document UUIDs.</param>
    /// <param name="createdFrom">Inclusive creation time bound.</param>
    /// <param name="createdTo">Exclusive creation time bound.</param>
    /// <returns>A paginator over the documents. It makes no request until it is used.</returns>
    public EcourierPaginator<DocumentListItemData> List(
        IReadOnlyList<DocumentStatus>? status = null,
        IReadOnlyList<Channel>? channel = null,
        IReadOnlyList<string>? companyId = null,
        IReadOnlyList<Direction>? direction = null,
        int perPage = 25,
        IReadOnlyList<DocumentType>? type = null,
        IReadOnlyList<string>? ublId = null,
        IReadOnlyList<string>? ublUuid = null,
        DateTimeOffset? createdFrom = null,
        DateTimeOffset? createdTo = null)
    {
        transport.EnsureOpen();
        var query = new Query();
        query.Add("filter[status][]", status);
        query.Add("filter[channel][]", channel);
        query.Add("filter[company_id][]", companyId);
        query.Add("filter[direction][]", direction);
        query.Add("filter[type][]", type);
        query.Add("filter[ubl_id][]", ublId);
        query.Add("filter[ubl_uuid][]", ublUuid);
        query.Add("filter[created_from]", Timestamp(createdFrom));
        query.Add("filter[created_to]", Timestamp(createdTo));
        query.Add("per_page", perPage.ToString(CultureInfo.InvariantCulture));
        return new EcourierPaginator<DocumentListItemData>(
            transport, query.Append("documents"), DocumentListItemData.Read);
    }

    private static string? Timestamp(DateTimeOffset? value) =>
        value?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture);

    /// <summary>Get all details about a given document.</summary>
    /// <param name="document">The document ID.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The document.</returns>
    public Task<DocumentData> FindAsync(
        string document,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync($"documents/{HttpTransport.Segment(document)}", DocumentData.Read, cancellationToken);

    /// <summary>
    /// Returns the HTTP response of <see cref="FindAsync"/>, which gets all details about a given document.
    /// </summary>
    /// <param name="document">The document ID.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The HTTP response of <see cref="FindAsync"/>. The caller disposes it.</returns>
    public Task<HttpResponseMessage> GetAsync(
        string document,
        CancellationToken cancellationToken = default) =>
        transport.GetAsync($"documents/{HttpTransport.Segment(document)}", cancellationToken);

    /// <summary>Send your invoices and credit notes as simplified JSON.</summary>
    /// <remarks>
    /// eCourier converts it to the appropriate XML schema for the selected channel, so you only need to maintain one
    /// schema on your end.
    /// </remarks>
    /// <param name="channel">The channel to send the document via.</param>
    /// <param name="document">The invoice or credit note document to send.</param>
    /// <param name="idempotencyKey">Key for repeating the same submission.</param>
    /// <param name="idempotencyKeyTtl">Lifetime of the key in seconds.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The unique identifier of the document.</returns>
    public Task<SendDocumentData> SendJsonAsync(
        Channel channel,
        InvoiceDocumentData document,
        string? idempotencyKey = null,
        int? idempotencyKeyTtl = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        return transport.JsonAsync(HttpMethod.Post, "documents/json", (channel, document),
            static (json, body) =>
            {
                json.Value("channel", body.channel);
                json.Object("document", body.document, InvoiceDocumentData.Write);
            },
            SendDocumentData.Read, cancellationToken, headers: SubmissionHeaders(idempotencyKey, idempotencyKeyTtl));
    }

    /// <summary>Send your document as raw XML and maintain full control over the XML.</summary>
    /// <remarks>
    /// <para>
    /// The document is accepted immediately; schema and rule validation run asynchronously in a queue. Use
    /// <see cref="FindAsync"/> or webhooks to see validation or delivery outcomes. You must use the appropriate XML
    /// schema for the given channel.
    /// </para>
    /// <para>
    /// <see href="https://docs.ecourier.io/documentation/sending#sending-as-xml">More information</see>.
    /// </para>
    /// </remarks>
    /// <param name="xml">The XML of the document. It is sent as it is.</param>
    /// <param name="channel">The channel to send the document to.</param>
    /// <param name="senderScheme">The identifier scheme for the sender.</param>
    /// <param name="senderId">The sender identifier within the given scheme.</param>
    /// <param name="recipientScheme">The identifier scheme for the recipient.</param>
    /// <param name="recipientId">The recipient identifier within the given scheme.</param>
    /// <param name="idempotencyKey">Key for repeating the same submission.</param>
    /// <param name="idempotencyKeyTtl">Lifetime of the key in seconds.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The unique identifier of the document.</returns>
    public Task<SendDocumentData> SendXmlAsync(
        byte[] xml,
        Channel channel,
        IdentifierScheme senderScheme,
        string senderId,
        IdentifierScheme recipientScheme,
        string recipientId,
        string? idempotencyKey = null,
        int? idempotencyKeyTtl = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(xml);
        ArgumentNullException.ThrowIfNull(senderId);
        ArgumentNullException.ThrowIfNull(recipientId);
        (string, string, string)[] headers =
        [
            ("Ecourier-Channel", channel.ToString(), nameof(channel)),
            ("Ecourier-Sender-Scheme", senderScheme.ToString(), nameof(senderScheme)),
            ("Ecourier-Sender-Id", senderId, nameof(senderId)),
            ("Ecourier-Recipient-Scheme", recipientScheme.ToString(), nameof(recipientScheme)),
            ("Ecourier-Recipient-Id", recipientId, nameof(recipientId)),
            .. SubmissionHeaders(idempotencyKey, idempotencyKeyTtl),
        ];
        return transport.UploadAsync("documents/xml", xml, headers, SendDocumentData.Read, cancellationToken);
    }

    private static IEnumerable<(string, string, string)> SubmissionHeaders(
        string? idempotencyKey, int? idempotencyKeyTtl)
    {
        if (idempotencyKey is not null)
        {
            if (idempotencyKey is [' ' or '\t', ..] or [.., ' ' or '\t'])
            {
                throw new ArgumentException("The key cannot start or end with a space or tab.", nameof(idempotencyKey));
            }

            yield return ("Idempotency-Key", idempotencyKey, nameof(idempotencyKey));
        }

        if (idempotencyKeyTtl is int ttl)
        {
            yield return ("Idempotency-Key-TTL", ttl.ToString(CultureInfo.InvariantCulture), nameof(idempotencyKeyTtl));
        }
    }

    /// <summary>Get content as XML. Returns a stream of the document's XML, which the caller closes.</summary>
    /// <remarks>
    /// The request timeout ends when the stream is returned. An asynchronous read that gets no byte for as long as that
    /// timeout throws <see cref="IOException"/>.
    /// </remarks>
    /// <param name="document">The document ID.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>A stream of the document's XML.</returns>
    /// <exception cref="GoneException">
    /// The document has expired, and its content has been deleted for privacy reasons.
    /// </exception>
    public Task<Stream> ContentAsXmlAsync(
        string document,
        CancellationToken cancellationToken = default)
    {
        var path = $"documents/{HttpTransport.Segment(document)}/xml";
        return transport.StreamAsync(path, cancellationToken);
    }

    /// <summary>
    /// Renders the document's XML content as a human-readable HTML page. Returns a stream, which the caller closes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method is experimental. HTML rendering is still work in progress and may change.
    /// </para>
    /// <para>
    /// The request timeout ends when the stream is returned. An asynchronous read that gets no byte for as long as that
    /// timeout throws <see cref="IOException"/>.
    /// </para>
    /// </remarks>
    /// <param name="document">The document ID.</param>
    /// <param name="locale">The language used for labels in the rendered document. Defaults to <c>en</c>.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>A stream of the HTML page.</returns>
    /// <exception cref="GoneException">The document's XML is no longer stored.</exception>
    /// <exception cref="ValidationException">
    /// The document type has no rendering (only invoices and credit notes do, except XRechnung Extension documents), or
    /// the document cannot be rendered.
    /// </exception>
    public Task<Stream> RenderAsHtmlAsync(
        string document,
        Locale? locale = null,
        CancellationToken cancellationToken = default)
    {
        var path = $"documents/{HttpTransport.Segment(document)}/html";
        var query = new Query();
        query.Add("locale", locale?.ToString());
        path = query.Append(path);
        return transport.StreamAsync(path, cancellationToken);
    }

    /// <summary>
    /// Renders the document's XML content as a human-readable PDF. Returns a stream, which the caller closes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This method is experimental. PDF rendering is still work in progress and may change.
    /// </para>
    /// <para>
    /// The request timeout ends when the stream is returned. An asynchronous read that gets no byte for as long as that
    /// timeout throws <see cref="IOException"/>.
    /// </para>
    /// </remarks>
    /// <param name="document">The document ID.</param>
    /// <param name="locale">The language used for labels in the rendered document. Defaults to <c>en</c>.</param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>A stream of the PDF.</returns>
    /// <exception cref="GoneException">The document's XML is no longer stored.</exception>
    /// <exception cref="ValidationException">
    /// The document type has no rendering (only invoices and credit notes do, except XRechnung Extension documents), or
    /// the document cannot be rendered.
    /// </exception>
    public Task<Stream> RenderAsPdfAsync(
        string document,
        Locale? locale = null,
        CancellationToken cancellationToken = default)
    {
        var path = $"documents/{HttpTransport.Segment(document)}/pdf";
        var query = new Query();
        query.Add("locale", locale?.ToString());
        path = query.Append(path);
        return transport.StreamAsync(path, cancellationToken);
    }

    /// <summary>Change the delivery status of a received document.</summary>
    /// <remarks>
    /// Set <paramref name="delivered"/> to true to mark it as <c>Delivered</c>, or to false to move it back to
    /// <c>Ready</c>. Only documents with direction <c>Receive</c> and status <c>Ready</c> or <c>Delivered</c> can be
    /// updated.
    /// </remarks>
    /// <param name="document">The document ID.</param>
    /// <param name="delivered">
    /// Whether the document has been delivered. Set to false to move it back to <c>Ready</c>.
    /// </param>
    /// <param name="cancellationToken">Cancels the pending HTTP request.</param>
    /// <returns>The document, with its new status.</returns>
    public Task<DocumentData> MarkDeliveredAsync(
        string document,
        bool delivered = true,
        CancellationToken cancellationToken = default) =>
        transport.JsonAsync(HttpMethod.Patch, $"documents/{HttpTransport.Segment(document)}/delivered", delivered,
            static (json, value) => json.Boolean("delivered", value), DocumentData.Read, cancellationToken);
}
