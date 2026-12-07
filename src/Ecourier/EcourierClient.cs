namespace Ecourier;

/// <summary>A reusable client for eCourier's REST API. One client can serve concurrent requests.</summary>
public sealed partial class EcourierClient : IDisposable
{
    private readonly HttpTransport transport;

    /// <summary>Creates a client. The key selects the workspace and its test or live mode.</summary>
    /// <param name="apiKey">Bearer credential issued by eCourier.</param>
    /// <param name="baseUrl">Full API root including the version path.</param>
    /// <param name="connectTimeout">Connection deadline as a duration. Defaults to ten seconds.</param>
    /// <param name="requestTimeout">
    /// Request deadline as a duration. Defaults to one hundred seconds. A download stream waits this long for its
    /// next bytes.
    /// </param>
    public EcourierClient(string apiKey, string baseUrl = "https://api.ecourier.io/v1",
        TimeSpan? connectTimeout = null, TimeSpan? requestTimeout = null)
    {
        transport = new HttpTransport(apiKey, baseUrl, connectTimeout ?? TimeSpan.FromSeconds(10),
            requestTimeout ?? TimeSpan.FromSeconds(100));
        Companies = new CompaniesResource(transport);
        Documents = new DocumentsResource(transport);
        Participants = new ParticipantsResource(transport);
        Lookup = new LookupResource(transport);
    }

    /// <summary>Register and manage companies in this workspace.</summary>
    public CompaniesResource Companies { get; }

    /// <summary>Send, read and acknowledge documents.</summary>
    public DocumentsResource Documents { get; }

    /// <summary>Register and update network participants.</summary>
    public ParticipantsResource Participants { get; }

    /// <summary>Look up participants in network registries.</summary>
    public LookupResource Lookup { get; }

    /// <summary>Releases the HTTP client and its connections.</summary>
    public void Dispose() => transport.Dispose();
}
