using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Xml.Linq;

namespace Ecourier.Tests;

// The package as a caller gets it. It is packed the way a release packs it and installed into an empty project,
// from a folder of its own, so that nothing is read from the source tree or from a package cache.
[TestClass]
internal sealed class PackageTests
{
    private const string Version = "0.0.0";

    // A build takes minutes on a busy machine, so the test that runs one has longer than the others.
    private const int BuildLimit = 300_000;
    private static readonly XNamespace Nuspec = "http://schemas.microsoft.com/packaging/2012/06/nuspec.xsd";
    private static string folder = "";

    private static string Feed => Path.Combine(folder, "feed");

    [ClassInitialize]
    public static async Task InstallAsync(TestContext _)
    {
        folder = Directory.CreateTempSubdirectory("ecourier-package-").FullName;

        // The projects made here are outside the repository. They get its global.json, so that the .NET SDK that
        // builds them is the one that builds the package, and not the newest one installed.
        File.Copy(Repository.At("global.json"), Path.Combine(folder, "global.json"));
        await DotnetAsync("pack", Repository.At("src", "Ecourier"), "--no-restore", "--output", Feed);
        var project = await ProjectAsync("consumer", """
            using Ecourier;
            using var client = new EcourierClient("local-credential", args[0]);
            using HttpResponseMessage response = await client.RequestAsync("GET", "sample");
            response.EnsureSuccessStatusCode();
            """);
        var examples = Repository.At("tests", "Ecourier.Tests", "Examples.cs");
        File.Copy(examples, Path.Combine(folder, "consumer", "Examples.cs"));
        await DotnetAsync("build", project, "--no-restore");
    }

    [ClassCleanup]
    public static void Remove() => Directory.Delete(folder, recursive: true);

    [TestMethod]
    public void TestSourceHoldsThePlaceholderVersion()
    {
        var project = XDocument.Load(Repository.At("src", "Ecourier", "Ecourier.csproj"));
        Assert.AreEqual(Version, project.Descendants("Version").Single().Value);
    }

    [TestMethod]
    public void TestPackageMetadataIsWhatARegistryShows()
    {
        using var package = ZipFile.OpenRead(Path.Combine(Feed, $"ecourier.{Version}.nupkg"));
        using var nuspec = package.GetEntry("ecourier.nuspec")!.Open();
        var metadata = XDocument.Load(nuspec).Root!.Element(Nuspec + "metadata")!;
        (string Name, string Value)[] expected =
        [
            ("id", "ecourier"), ("version", Version), ("license", "MIT"), ("readme", "README.md"),
        ];
        foreach (var (name, value) in expected)
        {
            Assert.AreEqual(value, metadata.Element(Nuspec + name)?.Value, name);
        }

        var repository = metadata.Element(Nuspec + "repository")?.Attribute("url")?.Value;
        Assert.AreEqual("https://github.com/ecourier-io/csharp-sdk", repository);
        Assert.IsFalse(metadata.Descendants(Nuspec + "dependency").Any(), "The package has a dependency.");
    }

    [TestMethod]
    public void TestPackageHoldsOnlyWhatACallerNeeds()
    {
        using var package = ZipFile.OpenRead(Path.Combine(Feed, $"ecourier.{Version}.nupkg"));
        string[] needed =
        [
            "ecourier.nuspec", "LICENSE", "README.md", "lib/net10.0/Ecourier.dll", "lib/net10.0/Ecourier.xml",
        ];

        // What is left is what every NuGet package has, to say what the archive is.
        var other = package.Entries.Select(entry => entry.FullName).Except(needed).Where(name =>
            name is not ("_rels/.rels" or "[Content_Types].xml") &&
            !name.StartsWith("package/services/metadata/core-properties/", StringComparison.Ordinal));
        Assert.AreEqual("", string.Join(", ", other));
        Assert.AreEqual("", string.Join(", ", needed.Except(package.Entries.Select(entry => entry.FullName))));
    }

    [TestMethod]
    public async Task TestInstalledPackageSendsItsVersion()
    {
        List<Received> requests = [];
        await using var server = LocalServer.Recording(requests);

        // The program runs on the runtime these tests run on, which is not always the one it was built for.
        var runtime = new DirectoryInfo(RuntimeEnvironment.GetRuntimeDirectory()).Name;
        var program = Path.Combine(folder, "consumer", "bin", "Debug", "net10.0", "Consumer.dll");
        await DotnetAsync("exec", "--fx-version", runtime, program, server.Address);
        Assert.HasCount(1, requests);
        Assert.AreEqual("/v1/sample", requests[0].Target);
        Assert.StartsWith($"ecourier-csharp-sdk/{Version} ", requests[0].Header("User-Agent"));
    }

    // The types of the public methods leave no way to pass these values, so no request is made with one.
    [TestMethod]
    [Timeout(BuildLimit)]
    public async Task TestInvalidValuesDoNotCompile()
    {
        (string Statement, string Diagnostic)[] cases =
        [
            ("using var client = new EcourierClient(42);", "CS1503"),
            ("""WebhookSignature.Verify([], new[] { "signature" }, "secret");""", "CS1503"),
            ("""new InvoiceLineData { Id = "1", Name = "Item", Quantity = DateTime.Now };""", "CS0029"),
            ("""new InvoiceLineData { Id = "1", Name = "Item", Quantity = double.NaN };""", "CS0029"),
            ("""new EcourierClient("key", requestTimeout: double.PositiveInfinity);""", "CS1503"),
        ];
        var program = string.Join('\n', ["using Ecourier;", .. cases.Select(item => item.Statement)]);
        var project = await ProjectAsync("refused", program);
        string[] build = ["build", project, "--no-restore"];
        var (exitCode, output) = await Repository.RunAsync("dotnet", build, folder, Packages);
        Assert.AreNotEqual(0, exitCode, "The invalid calls compiled.");
        foreach (var (line, (statement, diagnostic)) in cases.Index())
        {
            // The first statement is on the second line of the program.
            Assert.MatchesRegex($@"Program\.cs\({line + 2},\d+\): error {diagnostic}", output, statement);
        }
    }

    private static string Packages => Path.Combine(folder, "packages");

    // Makes a project that installs the package from the folder it was packed into, with one program in it.
    // The program is run with dotnet, so it has no executable of its own: a newer SDK would fetch one for .NET 10 from
    // a registry, and the project restores from that folder alone.
    private static async Task<string> ProjectAsync(string name, string program)
    {
        var project = Path.Combine(Directory.CreateDirectory(Path.Combine(folder, name)).FullName, "Consumer.csproj");
        File.WriteAllText(Path.Combine(folder, name, "Program.cs"), program);
        File.WriteAllText(project, $"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <OutputType>Exe</OutputType>
                <UseAppHost>false</UseAppHost>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
                <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                <AnalysisLevel>latest-recommended</AnalysisLevel>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="ecourier" Version="{Version}" />
              </ItemGroup>
            </Project>
            """);
        await DotnetAsync("restore", project, "--source", Feed);
        return project;
    }

    private static async Task DotnetAsync(params string[] arguments)
    {
        var (exitCode, output) = await Repository.RunAsync("dotnet", arguments, folder, Packages);
        Assert.AreEqual(0, exitCode, output);
    }
}
