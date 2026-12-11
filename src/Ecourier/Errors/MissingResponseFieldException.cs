namespace Ecourier;

/// <summary>A successful response omitted a required field.</summary>
/// <param name="dataClass">Name of the model being read.</param>
/// <param name="field">Wire name of the missing field.</param>
/// <param name="response">Original response with its buffered body.</param>
public sealed class MissingResponseFieldException(string dataClass, string field, HttpResponseMessage response)
    : UnexpectedResponseException($"Missing {dataClass}.{field}.", response)
{
    /// <summary>Name of the model being read. <c>Page</c>, for a page of a list.</summary>
    public string DataClass { get; } = dataClass;

    /// <summary>
    /// Wire name of the missing field. For a page, its place in the response, such as <c>meta.last_page</c>.
    /// </summary>
    public string Field { get; } = field;
}
