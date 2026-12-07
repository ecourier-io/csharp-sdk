using System.Reflection;
using System.Runtime.InteropServices;

namespace Ecourier.Tests;

[TestClass]
internal sealed class ClientTests
{
    [TestMethod]
    public async Task TestUserAgentIdentifiesRuntimeAndPackage()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests);
        using var client = new EcourierClient("key", server.Address);
        using var response = await client.RequestAsync("GET", "check");
        var version = typeof(EcourierClient).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!;
        (OSPlatform Platform, string Family)[] families =
        [
            (OSPlatform.Windows, "Windows"), (OSPlatform.Linux, "Linux"), (OSPlatform.OSX, "Darwin"),
            (OSPlatform.FreeBSD, "BSD"),
        ];
        var os = families.Where(family => RuntimeInformation.IsOSPlatform(family.Platform))
            .Select(family => family.Family).FirstOrDefault("Unknown");
        var agent = $"ecourier-csharp-sdk/{version.InformationalVersion} (.NET {Environment.Version}; {os})";
        Assert.AreEqual($"{agent} dotnet-http-client", requests[0].Header("User-Agent"));
        Assert.HasCount(1, requests[0].Headers("User-Agent"));
    }

    [TestMethod]
    public async Task TestConcurrentRequestsKeepTheirOwnResult()
    {
        await using var server = new LocalServer((stream, request, token) =>
            LocalServer.ReplyAsync(stream, request.Target, 200, token));
        using var client = new EcourierClient("key", server.Address);
        await Task.WhenAll(Enumerable.Range(1, 24).Select(async number =>
        {
            using var response = await client.RequestAsync("GET", $"reports/{number}");
            Assert.IsTrue(await response.Content.ReadAsStringAsync() == $"/v1/reports/{number}", "crossed requests");
        }));
    }

    [TestMethod]
    public void TestClientStringHidesCredentials()
    {
        const string secret = "private example credential";
        using var client = new EcourierClient(secret);
        Assert.IsTrue(!client.ToString()!.Contains(secret, StringComparison.Ordinal), "exposed credential");
    }
}
