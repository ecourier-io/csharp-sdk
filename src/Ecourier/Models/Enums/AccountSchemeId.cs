#pragma warning disable CA1707 // An underscore separates a scheme authority from its code.
namespace Ecourier;

/// <summary>
/// Financial account scheme identifiers. Country-specific schemes are prefixed with ISO 3166-1 alpha-2 codes.
/// </summary>
public readonly record struct AccountSchemeId
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public AccountSchemeId(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>An International Bank Account Number (IBAN).</summary>
    public static AccountSchemeId IBAN => new("IBAN");

    /// <summary>A domestic bank account in Denmark (BBAN).</summary>
    public static AccountSchemeId DK_BBAN => new("DK:BBAN");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

