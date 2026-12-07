using System.Text.Json.Nodes;

namespace Ecourier.Tests.Conformance;

// The shared fixtures, in the folder CONFORMANCE_DIR names. They are not in this repository, so a run without that
// variable has none.
internal sealed class Suite
{
    private static readonly Lazy<Suite> Checked = new(() => new Suite());
    private readonly string folder = Path.Combine(Folder!, "conformance");
    private readonly JsonObject cases;

    // The pin is checked once, before the first fixture runs, and every fixture fails where it does not hold.
    private Suite()
    {
        var path = Environment.GetEnvironmentVariable("CONFORMANCE_LOCK");
        if (string.IsNullOrEmpty(path))
        {
            throw new InvalidOperationException("CONFORMANCE_LOCK is not set.");
        }

        var commit = JsonNode.Parse(File.ReadAllText(Path.GetFullPath(path, Repository.Root)))!["commit"];
        Pinned = commit is not null;
        if (Pinned && (Git("rev-parse", "HEAD") != commit!.GetValue<string>() || Git("status", "--porcelain") != ""))
        {
            throw new InvalidOperationException("The fixtures are not at the commit the lock file names, unchanged.");
        }

        cases = Yaml.Read(Path.Combine(folder, "must-fail.yaml"))["cases"]!.AsObject();
        if (!Names("must-fail").ToHashSet().SetEquals(cases.Select(item => item.Key)))
        {
            throw new InvalidOperationException("The must-fail fixtures and their cases differ.");
        }
    }

    // A path in either variable is taken from the repository's root, where the test command is run.
    internal static string? Folder => Environment.GetEnvironmentVariable("CONFORMANCE_DIR") is { Length: > 0 } path ?
        Path.GetFullPath(path, Repository.Root) : null;

    internal static Suite Current => Checked.Value;

    internal bool Pinned { get; }

    // The fixtures under a folder, each by its path without the extension. They are found by walking the folder,
    // so that a new fixture runs without a change here.
    internal static string[] Names(string group)
    {
        // A folder that is not there has no fixtures. A test whose fixtures were asked for fails when it gets none.
        var root = Path.Combine(Folder ?? "", "conformance", group);
        if (Folder is null || !Directory.Exists(root))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(root, "*.yaml", SearchOption.AllDirectories)
            .Select(file => Path.ChangeExtension(Path.GetRelativePath(root, file), null).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)];
    }

    internal Task RunAsync(string group, string name) =>
        Fixture.RunAsync(Yaml.Read(Path.Combine(folder, group, name + ".yaml")), Path.Combine(folder, "files"));

    // Where a must-fail fixture has to fail. Nothing else of its case is read.
    internal string At(string name) => cases[name]!["at"]!.GetValue<string>();

    private static string Git(params string[] arguments)
    {
        var (exitCode, output) = Repository.RunAsync("git", ["-C", Folder!, .. arguments]).GetAwaiter().GetResult();
        return exitCode == 0 ? output.Trim() : throw new InvalidOperationException(output);
    }
}
