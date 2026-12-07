namespace Ecourier.Tests;

[TestClass]
internal sealed class WebhookTests
{
    [TestMethod]
    public void TestConstantTimeSignatureComparison()
    {
        var path = Repository.At("src", "Ecourier", "Webhooks", "WebhookSignature.cs");
        Assert.Contains("CryptographicOperations.FixedTimeEquals(", File.ReadAllText(path));
    }

    [TestMethod]
    public void TestHistoricalWebhookDefaults()
    {
        var body = """{"event_id":"id","event":"Document.Send.Created","payload":{"document":{}}}"""u8.ToArray();
        var parsed = WebhookEventFactory.FromRequestBody(body);
        Assert.IsTrue(parsed is DocumentWebhook { Document: { Attempts.Count: 0, WebUrl: null } }, "historical fields");
        Assert.IsTrue(parsed.OccurredAt is null && parsed.Version is null, "historical envelope");
        Assert.IsTrue(parsed is DocumentWebhook { Document.CreatedAt: var timestamp } && timestamp == default,
            "historical timestamp representation");
        Assert.IsTrue(parsed is DocumentWebhook { Document.Status: var status } && status.ToString().Length == 0,
            "historical enum representation");
        Assert.IsTrue(default(Mode).ToString().Length == 0 && new Mode("Later").ToString() == "Later",
            "open enum strings");
    }

    [TestMethod]
    public void TestEmptyEnumValuesAreEqual()
    {
        Assert.IsTrue(default(Mode) == new Mode("") && default(Mode).GetHashCode() == new Mode("").GetHashCode(),
            "an enum made from an empty string differs from the default one");
        Assert.IsTrue(new Mode("Live") == Mode.Live && new Mode("live") != Mode.Live, "enum equality");
    }
}
