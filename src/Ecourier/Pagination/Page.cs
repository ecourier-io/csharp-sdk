namespace Ecourier;

/// <summary>A page of results with its position in the collection.</summary>
public sealed record Page<T>
{
    /// <summary>Items returned by this page request.</summary>
    public required IReadOnlyList<T> Items { get; init; }

    /// <summary>One-based number of this page.</summary>
    public required int CurrentPage { get; init; }

    /// <summary>Last available page number.</summary>
    public required int LastPage { get; init; }

    /// <summary>Number of items shown per page.</summary>
    public required int PerPage { get; init; }

    /// <summary>Total number of items being paginated.</summary>
    public required int Total { get; init; }
}
