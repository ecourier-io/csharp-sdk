using System.Collections;

namespace Ecourier.Tests;

// Detects a closed or canceled operation touching an application-provided collection.
internal sealed class UnreadList<T> : IReadOnlyList<T>
{
    public int Count => throw new AssertFailedException("Read the collection count.");
    public T this[int index] => throw new AssertFailedException("Indexed the collection.");
    public IEnumerator<T> GetEnumerator() => throw new AssertFailedException("Enumerated the collection.");
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
