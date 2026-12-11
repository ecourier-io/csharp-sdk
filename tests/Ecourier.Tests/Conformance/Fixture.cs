using System.Text.Json.Nodes;

namespace Ecourier.Tests.Conformance;

// Runs one fixture: the SDK is called as the fixture says against a local server, and what came of the call is held
// against what the fixture expects. A fixture that is not met ends with a Mismatch that names the place.
internal static class Fixture
{
    internal static async Task RunAsync(JsonObject fixture, string files)
    {
        if (fixture.ContainsKey("webhook"))
        {
            Webhook(fixture, files);
            return;
        }

        Validate(fixture);
        ValidateOutcome(fixture);
        var expect = fixture["expect"]!.AsObject();
        var conversation = new Conversation(fixture["exchanges"]!.AsArray(), files);
        JsonObject actual;
        await using (var server = conversation.Serve())
        {
            actual = await Caller.CallAsync(server.Address, fixture, files);
        }

        conversation.Finish();
        if (!Names(expect).SetEquals(Names(actual)))
        {
            throw new Mismatch(expect.Count > 0 ? "expect." + expect.First().Key : "expect", actual.ToJsonString());
        }

        CompareOutcome(expect, actual, files);
    }

    private static HashSet<string> Names(JsonObject data) => [.. data.Select(field => field.Key)];

    private static void Validate(JsonObject fixture)
    {
        Comparison.Keys(fixture, "operation call request description outside_spec exchanges expect", "");
        var expect = fixture["expect"]!.AsObject();
        Comparison.Keys(expect, "result items page response stream error", "expect");
        Known(expect, "stream", "file", "expect.stream");
        if (fixture.ContainsKey("request"))
        {
            Known(fixture["request"]!.AsObject(), "body", "file", "request.body");
        }

        Known(fixture, "call", "args raw page take", "call");
        foreach (var (index, exchange) in fixture["exchanges"]!.AsArray().Index())
        {
            ValidateExchange(exchange!.AsObject(), $"exchanges[{index}]");
        }

        Known(expect, "error", "type status code message fields response dataClass field " +
            "retryAfter limit remaining resetsAt", "expect.error");
    }

    // Checks the fields of a part of a fixture, where the fixture has that part.
    private static void Known(JsonObject data, string part, string allowed, string path)
    {
        if (data.ContainsKey(part))
        {
            Comparison.Keys(data[part], allowed, path);
        }
    }

    private static void ValidateExchange(JsonObject exchange, string root)
    {
        Comparison.Keys(exchange, "request response", root);
        var request = exchange["request"]!.AsObject();
        var response = exchange["response"]!.AsObject();
        Known(request, "body", "file", root + ".request.body");
        Known(response, "body", "file", root + ".response.body");
        foreach (var (field, part) in request["form"]?.AsObject() ?? [])
        {
            if (part is JsonObject)
            {
                Comparison.Keys(part, "file filename", $"{root}.request.form.{field}");
            }
        }

        Comparison.Keys(request, "method path query headers body json form", root + ".request");
        Comparison.Keys(response, "status headers json body disconnect cut_off", root + ".response");
    }

    private static void ValidateOutcome(JsonObject fixture)
    {
        Known(fixture, "request", "method path query headers json body", "request");
        var expect = fixture["expect"]!.AsObject();
        if (expect["response"] is { } response)
        {
            Comparison.Keys(response, "status json", "expect.response");
        }

        if (expect["error"]?["response"] is { } kept)
        {
            Comparison.Keys(kept, "status json", "expect.error.response");
        }

        Known(expect, "page", "items currentPage lastPage perPage total", "expect.page");
    }

    private static void CompareOutcome(JsonObject expect, JsonObject actual, string files)
    {
        RequireJson(expect, actual, "expect");
        RequireJson(expect["error"], actual["error"], "expect.error");
        if (expect.ContainsKey("stream"))
        {
            var content = File.ReadAllBytes(Path.Combine(files, expect["stream"]!["file"]!.GetValue<string>()));
            Comparison.Compare(Convert.ToBase64String(content), actual["stream"], "expect.stream");
        }
        else
        {
            Comparison.Compare(expect, actual, "expect");
        }
    }

    // A fixture that expects JSON in a response is not met by a response whose body is not JSON, also where the
    // fixture expects that JSON to be null.
    private static void RequireJson(JsonNode? expect, JsonNode? actual, string path)
    {
        if (expect?["response"] is JsonObject wanted && wanted.ContainsKey("json") &&
            !(actual?["response"] is JsonObject received && received.ContainsKey("json")))
        {
            throw new Mismatch(path + ".response.json", "response body was not JSON");
        }
    }

    private static void Webhook(JsonObject fixture, string files)
    {
        Comparison.Keys(fixture, "description outside_spec event webhook expect", "");
        var hook = fixture["webhook"]!.AsObject();
        Comparison.Keys(hook, "body signature secret", "webhook");
        Comparison.Keys(hook["body"], "file", "webhook.body");
        var expect = fixture["expect"]!.AsObject();
        Comparison.Keys(expect, "verify parse", "expect");
        Known(expect, "parse", "error class event fields", "expect.parse");
        var body = File.ReadAllBytes(Path.Combine(files, hook["body"]!["file"]!.GetValue<string>()));
        var actual = Caller.Webhook(body, hook["signature"]?.GetValue<string>(), hook["secret"]!.GetValue<string>(),
            expect.ContainsKey("parse"));
        Comparison.Compare(expect["verify"], actual["verify"], "expect.verify");
        if (expect["parse"] is JsonObject parse)
        {
            // An error is compared first, so that a parse that fails is reported as one, and not as its first field.
            var parsed = actual["parse"]!.AsObject();
            if (parse.ContainsKey("error") || parsed.ContainsKey("error"))
            {
                Comparison.Compare(parse["error"], parsed["error"], "expect.parse.error");
            }

            Comparison.Compare(parse, parsed, "expect.parse");
        }
    }
}
