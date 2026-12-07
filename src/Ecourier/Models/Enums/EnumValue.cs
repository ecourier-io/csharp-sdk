namespace Ecourier;

internal static class EnumValue
{
    internal static string? Normalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.Length == 0 ? null : value;
    }
}
