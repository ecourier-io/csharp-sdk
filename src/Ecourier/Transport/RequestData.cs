using System.Buffers;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Ecourier;

internal static class RequestData
{
    internal static HttpContent Json<T>(T body, Action<ModelWriter, T> write, string? argument)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            new ModelWriter(json, argument).Write(body, write);
        }

        return Typed(new ReadOnlyMemoryContent(buffer.WrittenMemory), "application/json");
    }

    internal static HttpContent Json(JsonElement value)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            value.WriteTo(json);
        }

        return Typed(new ReadOnlyMemoryContent(buffer.WrittenMemory), "application/json");
    }

    internal static HttpContent Bytes(byte[] data, string media) => Typed(new ByteArrayContent(data), media);

    private static HttpContent Typed(HttpContent content, string media)
    {
        content.Headers.ContentType = new MediaTypeHeaderValue(media);
        return content;
    }
}

internal sealed class Query
{
    private readonly List<string> fields = [];

    internal void Add<T>(string name, IReadOnlyList<T>? values)
    {
        if (values is null)
        {
            return;
        }

        foreach (var value in values)
        {
            Add(name, value?.ToString());
        }
    }

    internal void Add(string name, string? value)
    {
        if (value is not null)
        {
            fields.Add($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}");
        }
    }

    internal string Append(string path)
    {
        if (fields.Count == 0)
        {
            return path;
        }

        var fragment = path.IndexOf('#', StringComparison.Ordinal);
        var end = fragment < 0 ? path.Length : fragment;
        var queryStart = path.AsSpan(0, end).IndexOf('?');
        var separator = "?";
        if (queryStart >= 0)
        {
            separator = end == queryStart + 1 || path[end - 1] == '&' ? "" : "&";
        }

        return path.Insert(end, separator + string.Join('&', fields));
    }
}
