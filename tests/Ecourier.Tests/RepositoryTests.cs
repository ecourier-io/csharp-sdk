using System.Globalization;
using System.Text.RegularExpressions;

namespace Ecourier.Tests;

// What holds for the files of the repository, and for the run of the tests itself.
[TestClass]
internal sealed partial class RepositoryTests
{
    [GeneratedRegex("```csharp\n(.*?)\n```", RegexOptions.Singleline)]
    private static partial Regex Example();

    // The formatter loads the whole solution, which takes minutes on a busy machine, so this test has longer.
    [TestMethod]
    [Timeout(300_000)]
    public async Task TestSourceIsFormatted()
    {
        var (exitCode, output) = await Repository.RunAsync("dotnet",
            ["format", "Ecourier.slnx", "--no-restore", "--verify-no-changes"]);
        Assert.AreEqual(0, exitCode, output);
    }

    [TestMethod]
    public void TestNoLineIsLongerThan120Characters()
    {
        string[] folders = ["src", "tests"];
        var files = folders.SelectMany(folder =>
            Directory.EnumerateFiles(Repository.At(folder), "*.cs", SearchOption.AllDirectories));
        var source = files.Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));
        var found = source.SelectMany(file => File.ReadLines(file).Index().Where(line => line.Item.Length > 120)
            .Select(line => $"{Path.GetRelativePath(Repository.Root, file)}:{line.Index + 1}"));
        Assert.AreEqual("", string.Join(", ", found));
    }

    // The examples in the README are the ones in Examples.cs, which is compiled here and against the package.
    [TestMethod]
    public void TestReadmeExamplesAreTheCompiledOnes()
    {
        var path = Repository.At("tests", "Ecourier.Tests", "Examples.cs");
        var compiled = File.ReadAllText(path).ReplaceLineEndings("\n");
        var examples = Example().Matches(File.ReadAllText(Repository.At("README.md")).ReplaceLineEndings("\n"));
        Assert.AreNotEqual(0, examples.Count);
        foreach (var example in examples.Select(match => match.Groups[1].Value))
        {
            var indented = example.Split('\n').Select(line => line.Length > 0 ? "        " + line : line);
            Assert.IsTrue(compiled.Contains(string.Join('\n', indented), StringComparison.Ordinal), example);
        }
    }

    // TEST_DOTNET_MAJOR asks for the tests to run on that version of .NET, as CI does for each supported one. Where
    // they run on another, this fails, so that a run is not taken for one it was not.
    [TestMethod]
    public void TestRunsOnTheRuntimeThatWasAskedFor()
    {
        var asked = Environment.GetEnvironmentVariable("TEST_DOTNET_MAJOR");
        var major = Environment.Version.Major.ToString(CultureInfo.InvariantCulture);
        Assert.IsTrue(string.IsNullOrEmpty(asked) || asked == major, $"The tests run on .NET {Environment.Version}.");
    }
}
