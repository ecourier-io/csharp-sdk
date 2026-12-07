using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Ecourier.Tests.Conformance;

// The local server of one fixture. It holds each request the SDK sends against the exchange at that place in the
// fixture, and answers as the exchange says.
internal sealed class Conversation(JsonArray exchanges, string files)
{
    private int count;
    private Exception? failure;

    internal LocalServer Serve() => new(HandleAsync);

    // Fails for what the server saw and the result of the call does not show: a request that differs from its
    // exchange, one that no exchange lists, or an exchange that never came.
    internal void Finish()
    {
        if (failure is not null)
        {
            throw failure;
        }

        if (count != exchanges.Count)
        {
            throw new Mismatch($"exchanges[{Math.Min(count, exchanges.Count)}]");
        }
    }

    private async Task HandleAsync(NetworkStream stream, Received request, CancellationToken token)
    {
        try
        {
            var index = Interlocked.Increment(ref count) - 1;
            if (index >= exchanges.Count)
            {
                throw new Mismatch($"exchanges[{index}]", "unexpected request");
            }

            var root = $"exchanges[{index}].request.";
            var expected = exchanges[index]!["request"]!.AsObject();
            CheckTarget(request, expected, root);
            CheckHeaders(request, expected["headers"]?.AsObject(), root);
            CheckBody(request, expected, root);
            await ReplyAsync(stream, exchanges[index]!["response"]!.AsObject(), token);
        }
        catch (Exception found) when (found is not OperationCanceledException)
        {
            // The SDK gets no answer to a request the fixture does not expect, and the first such request is kept.
            Interlocked.CompareExchange(ref failure, found, null);
            stream.Socket.Shutdown(SocketShutdown.Both);
        }
    }

    private static void CheckTarget(Received request, JsonObject expected, string root)
    {
        var target = request.Target.Split('?', 2);
        if (request.Method != expected["method"]!.GetValue<string>())
        {
            throw new Mismatch(root + "method");
        }

        // The fixture's path is under the API root, and the server is asked for it under /v1.
        string[] path = ["", "v1", .. Segments(expected["path"]!.GetValue<string>()).Skip(1)];
        if (!Segments(target[0]).SequenceEqual(path))
        {
            throw new Mismatch(root + "path");
        }

        if (!SameQuery(target.ElementAtOrDefault(1) ?? "", expected["query"]?.AsObject()))
        {
            throw new Mismatch(root + "query");
        }
    }

    // A path is compared segment by segment, so that an encoded slash in a segment is not taken for a separator.
    private static IEnumerable<string> Segments(string path) => path.Split('/').Select(Uri.UnescapeDataString);

    private static bool SameQuery(string query, JsonObject? expected)
    {
        var sent = new Dictionary<string, List<string?>>();
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2).Select(part => Uri.UnescapeDataString(part.Replace('+', ' '))).ToArray();
            if (!sent.TryGetValue(parts[0], out var values))
            {
                sent[parts[0]] = values = [];
            }

            values.Add(parts.ElementAtOrDefault(1) ?? "");
        }

        return sent.Count == (expected?.Count ?? 0) && sent.All(parameter =>
            expected!.TryGetPropertyValue(parameter.Key, out var value) &&
            parameter.Value.SequenceEqual(value is JsonArray list ? list.Select(Text) : [Text(value)]));
    }

    private static string? Text(JsonNode? value) =>
        value?.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : null;

    private static void CheckHeaders(Received request, JsonObject? headers, string root)
    {
        var expected = new Dictionary<string, JsonNode?> { ["Authorization"] = "Bearer test-api-key" };
        foreach (var (name, value) in headers ?? [])
        {
            expected[name] = value;
        }

        foreach (var (name, value) in expected)
        {
            if (value is JsonObject pattern)
            {
                Comparison.Keys(pattern, "matches", root + "headers." + name);
            }

            if (!SameHeader(request.Header(name), value))
            {
                throw new Mismatch(root + "headers");
            }
        }
    }

    // A header the fixture gives as null is one the request does not have.
    private static bool SameHeader(string? sent, JsonNode? expected) => expected switch
    {
        null => sent is null,
        JsonObject pattern => sent is not null &&
            Regex.IsMatch(sent, $@"\A(?:{pattern["matches"]!.GetValue<string>()})\z"),
        _ => sent is not null && sent == Text(expected),
    };

    private void CheckBody(Received request, JsonObject expected, string root)
    {
        // The server reads a body one character for each byte, so this gives its bytes back.
        var body = Encoding.Latin1.GetBytes(request.Body);
        if (expected.ContainsKey("json"))
        {
            CheckJson(body, expected["json"], root + "json");
        }
        else if (expected["form"] is JsonObject form)
        {
            CheckForm(request, form, root + "form");
        }
        else if (expected["body"] is JsonObject source)
        {
            if (!body.AsSpan().SequenceEqual(Held(source)))
            {
                throw new Mismatch(root + "body");
            }
        }
        else if (body.Length > 0)
        {
            // A body nobody expected is reported as the kind of body it says it is.
            var media = request.Header("Content-Type")?.Split(';')[0].Trim() ?? "";
            throw new Mismatch(root + (Is(media, "application/json") ? "json" :
                Is(media, "multipart/form-data") ? "form" : "body"));
        }
    }

    private static bool Is(string media, string type) => media.Equals(type, StringComparison.OrdinalIgnoreCase);

    private byte[] Held(JsonNode source) => File.ReadAllBytes(Path.Combine(files, source["file"]!.GetValue<string>()));

    private static void CheckJson(byte[] body, JsonNode? expected, string path)
    {
        try
        {
            using var sent = JsonDocument.Parse(body);
            if (Comparison.Same(sent.RootElement, JsonSerializer.SerializeToElement(expected)))
            {
                return;
            }
        }
        catch (JsonException)
        {
            // A body that is not JSON differs from the JSON the fixture expects.
        }

        throw new Mismatch(path);
    }

    private void CheckForm(Received request, JsonObject expected, string path)
    {
        var seen = new HashSet<string>();
        foreach (var part in FormPart.Of(request))
        {
            if (!seen.Add(part.Name) || !expected.TryGetPropertyValue(part.Name, out var item) || !SamePart(part, item))
            {
                throw new Mismatch(path);
            }
        }

        if (seen.Count != expected.Count)
        {
            throw new Mismatch(path);
        }
    }

    private bool SamePart(FormPart part, JsonNode? expected)
    {
        if (expected is not JsonObject upload)
        {
            return part.Content.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(expected!.GetValue<string>()));
        }

        // A fixture that gives * as the name of a file takes any name, and not a part that has none.
        var name = Text(upload["filename"]);
        return !string.IsNullOrEmpty(part.FileName) && (name == "*" || name == part.FileName) &&
            part.Content.AsSpan().SequenceEqual(Held(upload));
    }

    private async Task ReplyAsync(NetworkStream stream, JsonObject response, CancellationToken token)
    {
        if (response["disconnect"]?.GetValue<bool>() == true)
        {
            stream.Socket.Shutdown(SocketShutdown.Both);
            return;
        }

        var body = response.ContainsKey("json") ? Encoding.UTF8.GetBytes(response["json"]?.ToJsonString() ?? "null") :
            response["body"] is { } source ? Held(source) : [];
        await stream.WriteAsync(Encoding.Latin1.GetBytes(Head(response, body.Length)), token);

        // A reply that is cut off ends halfway through the body its headers promise.
        var cutOff = response["cut_off"]?.GetValue<bool>() == true;
        await stream.WriteAsync(body.AsMemory(0, cutOff ? body.Length / 2 : body.Length), token);
        if (cutOff)
        {
            stream.Socket.Shutdown(SocketShutdown.Both);
        }
    }

    private static string Head(JsonObject response, int length)
    {
        var headers = (response["headers"]?.AsObject() ?? []).ToDictionary(item => item.Key, item => item.Value);
        if (response.ContainsKey("json"))
        {
            headers.TryAdd("Content-Type", "application/json");
        }

        var head = new StringBuilder($"HTTP/1.1 {response["status"]!.GetValue<int>()} Response\r\n");
        foreach (var (name, value) in headers)
        {
            head.Append(name).Append(": ").Append(value).Append("\r\n");
        }

        return head.Append("Content-Length: ").Append(length).Append("\r\n\r\n").ToString();
    }
}
