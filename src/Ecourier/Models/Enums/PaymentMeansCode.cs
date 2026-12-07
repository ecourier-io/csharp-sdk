namespace Ecourier;

/// <summary>Payment means codes based on UN/EDIFACT UNCL4461.</summary>
public readonly record struct PaymentMeansCode
{
    // Null in the default value, which is what a field holds when an older event lacks it. An empty string is
    // kept as null too, so that the two are equal.
    private readonly string? wireValue;

    /// <summary>Preserves the supplied wire value, including a value introduced later.</summary>
    public PaymentMeansCode(string value) => wireValue = EnumValue.Normalize(value);

    /// <summary>Credit transfer to an IBAN (code <c>30</c>). Set <c>Account.Scheme</c> to <c>IBAN</c>.</summary>
    public static PaymentMeansCode CreditTransfer => new("30");

    /// <summary>
    /// Bank transfer to an IBAN (code <c>31</c>). Set <c>Account.Scheme</c> to <c>IBAN</c> and <c>Account.BankId</c> to
    /// the BIC.
    /// </summary>
    public static PaymentMeansCode DebitTransfer => new("31");

    /// <summary>
    /// Bank transfer to a domestic bank account (code <c>42</c>). Set <c>Account.Scheme</c> to the account's scheme
    /// (<c>DK:BBAN</c>) and <c>Account.BankId</c> to its bank code (the 4-digit registration number).
    /// </summary>
    public static PaymentMeansCode PaymentToAccount => new("42");

    /// <summary>Returns the value sent over the network. The default value returns an empty string.</summary>
    public override string ToString() => wireValue ?? "";
}

