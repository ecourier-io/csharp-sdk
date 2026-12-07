namespace Ecourier.Tests.Conformance;

[TestClass]
internal sealed class FixtureTests
{
    // A fixture that cannot pass together with another one, by its name, with the reason. A fixture the SDK fails
    // is never here, and the list is empty at a release.
    private static readonly Dictionary<string, string> Skipped = [];

    private static string[] Fixtures => Suite.Names("fixtures");

    private static string[] MustFail => Suite.Names("must-fail");

    [TestMethod]
    [WithFixtures]
    public void TestFixturesAreThePinnedOnes()
    {
        if (!Suite.Current.Pinned)
        {
            Assert.Inconclusive("The lock file names no commit, so the fixtures ran as their folder has them now.");
        }
    }

    [TestMethod]
    [WithFixtures]
    [DynamicData(nameof(Fixtures))]
    public async Task TestFixture(string name)
    {
        if (Skipped.TryGetValue(name, out var reason))
        {
            Assert.Inconclusive(reason);
        }

        await Suite.Current.RunAsync("fixtures", name);
    }

    // A must-fail fixture has one thing in it that a correct SDK does not meet. It is run as any other fixture is,
    // and shows that the code above fails where it should.
    [TestMethod]
    [WithFixtures]
    [DynamicData(nameof(MustFail))]
    public async Task TestMustFailFixture(string name)
    {
        var suite = Suite.Current;
        var failure = await Assert.ThrowsExactlyAsync<Mismatch>(() => suite.RunAsync("must-fail", name));
        Assert.AreEqual(suite.At(name), failure.Path);
    }
}
