using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ecourier.Tests.Conformance;

[TestClass]
internal sealed class ComparisonTests
{
    [TestMethod]
    [DataRow("1.0000000000000001", "1.00000000000000001", false)]
    [DataRow("1.00", "10e-1", true)]
    [DataRow("1", "1.0", false)]
    [DataRow("-0.0", "0e+4", true)]
    [DataRow("-100e3000000000", "-1e3000000002", true)]
    [DataRow("1e-500", "2e-500", false)]
    public void TestExactNumberComparison(string left, string right, bool equal)
    {
        using var first = JsonDocument.Parse(left);
        using var second = JsonDocument.Parse(right);
        Assert.AreEqual(equal, Comparison.Same(first.RootElement, second.RootElement));
    }

    [TestMethod]
    [DataRow("2026-03-01T15:00:00+15:00", "2026-03-01T00:00:00Z")]
    [DataRow("2026-02-28T00:01:00.123999-23:59", "2026-03-01T00:00:00.123Z")]
    public void TestEquivalentTimestampOffsets(string left, string right) =>
        Comparison.Compare(JsonValue.Create(left), JsonValue.Create(right), "timestamp");
}
