namespace Ecourier;

/// <summary>A successful response omitted a required field.</summary>
/// <param name="dataClass">Name of the model being read.</param>
/// <param name="field">Wire name of the missing field.</param>
public sealed class MissingResponseFieldException(string dataClass, string field)
    : Exception($"Missing {dataClass}.{field}.")
{
    /// <summary>Name of the model being read.</summary>
    public string DataClass { get; } = dataClass;

    /// <summary>Wire name of the missing field.</summary>
    public string Field { get; } = field;
}
