namespace Ecourier.Tests.Conformance;

// Marks a test that needs the shared fixtures. Without them the test is reported as skipped, with the reason, and
// is never left out without a word.
[AttributeUsage(AttributeTargets.Method)]
internal sealed class WithFixturesAttribute : ConditionBaseAttribute
{
    public WithFixturesAttribute()
        : base(ConditionMode.Include) =>
        IgnoreMessage = "The conformance fixtures were not run: CONFORMANCE_DIR is not set.";

    public override string GroupName => nameof(WithFixturesAttribute);

    public override bool IsConditionMet => Suite.Folder is not null;
}
