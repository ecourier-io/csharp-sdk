namespace Ecourier.Tests.Conformance;

// The place in a fixture that was not met, as a path into the fixture such as expect.result.name.
internal sealed class Mismatch(string path, string detail = "") : Exception($"{path}: {detail}")
{
    internal string Path { get; } = path;
}
