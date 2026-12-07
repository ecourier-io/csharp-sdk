using System.Buffers;
using System.Net;
using System.Reflection;

namespace Ecourier;

internal sealed partial class HttpTransport
{
    // The handler takes a connect timeout of at most int.MaxValue milliseconds, and the timer of the deadline one of
    // at most uint.MaxValue - 1. The limits are the whole days below those.
    private static readonly TimeSpan LongestConnectTimeout = TimeSpan.FromDays(24);
    private static readonly TimeSpan LongestRequestTimeout = TimeSpan.FromDays(49);

    // A tab and the visible characters of ASCII. The handler refuses any other in a header.
    private static readonly SearchValues<char> HeaderCharacters = SearchValues.Create(
        "\t !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~");

    private static readonly SearchValues<char> TokenCharacters = SearchValues.Create(
        "!#$%&'*+-.0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ^_`abcdefghijklmnopqrstuvwxyz|~");

    private static bool Sendable(string value) => !value.AsSpan().ContainsAnyExcept(HeaderCharacters);

    private static bool IsToken(string value) =>
        value.Length > 0 && !value.AsSpan().ContainsAnyExcept(TokenCharacters);

    private static Uri Root(string baseUrl)
    {
        ArgumentNullException.ThrowIfNull(baseUrl);
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var url))
        {
            throw new ArgumentException("baseUrl is not an absolute URL.", nameof(baseUrl));
        }

        if (url.UserInfo.Length > 0 || url.Query.Length > 0 || url.Fragment.Length > 0)
        {
            throw new ArgumentException(
                "baseUrl cannot have user information, a query, or a fragment.", nameof(baseUrl));
        }

        if (url.Scheme != Uri.UriSchemeHttps && !(url.Scheme == Uri.UriSchemeHttp && IsLoopback(url)))
        {
            throw new ArgumentException(
                "baseUrl must use https. Plain http is accepted for a loopback host alone.", nameof(baseUrl));
        }

        return new Uri(url.AbsoluteUri.TrimEnd('/') + "/");
    }

    // The hosts are listed here, and Uri.IsLoopback is not asked: it takes more, such as an IPv4 address written
    // as an IPv6 one. Uri has made "loopback" into "localhost" by now, so that name is accepted too.
    private static bool IsLoopback(Uri url) => url.HostNameType switch
    {
        UriHostNameType.IPv4 => IPAddress.Parse(url.DnsSafeHost).GetAddressBytes()[0] == 127,
        UriHostNameType.IPv6 => IPAddress.Parse(url.DnsSafeHost).Equals(IPAddress.IPv6Loopback),
        _ => url.IdnHost.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
            url.IdnHost.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase),
    };

    private static void Limit(TimeSpan timeout, TimeSpan longest, string name)
    {
        if (timeout <= TimeSpan.Zero || timeout > longest)
        {
            throw new ArgumentOutOfRangeException(
                name, $"{name} must be above zero and at most {longest.TotalDays:0} days.");
        }
    }

    private static string UserAgent()
    {
        var version = typeof(EcourierClient).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        return $"ecourier-csharp-sdk/{version!.InformationalVersion} (.NET {Environment.Version}; {Os()}) " +
            "dotnet-http-client";
    }

    private static string Os()
    {
        if (OperatingSystem.IsWindows())
        {
            return "Windows";
        }

        if (OperatingSystem.IsLinux())
        {
            return "Linux";
        }

        if (OperatingSystem.IsMacOS())
        {
            return "Darwin";
        }

        if (OperatingSystem.IsFreeBSD())
        {
            return "BSD";
        }

        return "Unknown";
    }
}
