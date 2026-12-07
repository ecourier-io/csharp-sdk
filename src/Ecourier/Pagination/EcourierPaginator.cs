using System.Globalization;
using System.Runtime.CompilerServices;

namespace Ecourier;

/// <summary>
/// Fetches a collection one page at a time as the caller iterates it. It makes no request until it is used.
/// </summary>
public sealed class EcourierPaginator<T> : IAsyncEnumerable<T>
{
    private readonly HttpTransport transport;
    private readonly string path;
    private readonly Func<ModelReader, T> item;

    internal EcourierPaginator(HttpTransport transport, string path, Func<ModelReader, T> item)
    {
        transport.EnsureOpen();
        this.transport = transport;
        this.path = path;
        this.item = item;
    }

    /// <summary>Iterates over matching items, fetching each page only as it is reached.</summary>
    public IAsyncEnumerable<T> Items() => this;

    private async IAsyncEnumerable<T> Enumerate([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var number = 1;
        int last;
        do
        {
            // Iteration needs the items and the number of the last page. A page that lacks another field is
            // still iterated over.
            (var items, last) = await FetchAsync(number++,
                json => (json.Objects("data", item), json.Section("meta").Integer("last_page")), cancellationToken)
                .ConfigureAwait(false);
            foreach (var value in items)
            {
                yield return value;
            }
        } while (number <= last);
    }

    /// <summary>Returns the items and metadata for one page in one HTTP request.</summary>
    /// <param name="number">The page to return, starting at 1.</param>
    /// <param name="cancellationToken">Cancels the pending request.</param>
    public Task<Page<T>> PageAsync(int number, CancellationToken cancellationToken = default) =>
        FetchAsync(number, Whole, cancellationToken);

    /// <summary>Returns an asynchronous enumerator over the matching items.</summary>
    /// <param name="cancellationToken">Cancels page requests.</param>
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        Enumerate(cancellationToken).GetAsyncEnumerator(cancellationToken);

    // A missing field of a page is reported for Page, whatever its items are.
    private Task<TPage> FetchAsync<TPage>(int number, Func<ModelReader, TPage> read, CancellationToken token)
    {
        var query = new Query();
        query.Add("page", number.ToString(CultureInfo.InvariantCulture));
        return transport.GetAsync(query.Append(path), "Page", read, token);
    }

    private Page<T> Whole(ModelReader json)
    {
        var items = json.Objects("data", item);
        var meta = json.Section("meta");
        return new Page<T>
        {
            Items = items,
            CurrentPage = meta.Integer("current_page"),
            LastPage = meta.Integer("last_page"),
            PerPage = meta.Integer("per_page"),
            Total = meta.Integer("total"),
        };
    }
}
