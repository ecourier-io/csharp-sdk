namespace Ecourier;

// A body that is JSON and cannot be read as the type expected. The transport turns it into
// UnexpectedResponseException, or into the error for a field where it is one of the two below, and the webhook parser
// turns each of the three into ArgumentException. A message names the type and the field, and never the value, which
// can be customer data.
internal class UnreadableException(string message) : Exception(message);

// A field that always has a value is absent, or null.
internal sealed class MissingValueException(string dataClass, string field)
    : UnreadableException($"{dataClass}.{field} is missing.")
{
    internal string DataClass { get; } = dataClass;

    internal string Field { get; } = field;
}

// A field has a value that its type cannot hold. For an item of a list, the field is the list.
internal sealed class InvalidValueException(string dataClass, string field, string expected)
    : UnreadableException($"{dataClass}.{field} is not {expected}.")
{
    internal string DataClass { get; } = dataClass;

    internal string Field { get; } = field;
}
