namespace Ecourier;

/// <summary>
/// A successful response has a value that a field's type cannot hold, such as a number where a string belongs, or a
/// timestamp that cannot be read.
/// </summary>
/// <param name="dataClass">Name of the model being read.</param>
/// <param name="field">Wire name of the field with the value.</param>
/// <param name="response">Original response with its buffered body.</param>
/// <param name="innerException">Failure that says what the field should hold, when available.</param>
public sealed class InvalidResponseFieldException(
    string dataClass, string field, HttpResponseMessage response, Exception? innerException = null)
    : UnexpectedResponseException($"{dataClass}.{field} has a value its type cannot hold.", response, innerException)
{
    /// <summary>Name of the model being read. <c>Page</c>, for a page of a list.</summary>
    public string DataClass { get; } = dataClass;

    /// <summary>
    /// Wire name of the field with the value. For a page, its place in the response, such as
    /// <c>meta.last_page</c>. For an item of the wrong type in a list, the list's name.
    /// </summary>
    public string Field { get; } = field;
}
