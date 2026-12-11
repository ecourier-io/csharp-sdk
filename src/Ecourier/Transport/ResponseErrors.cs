using System.Text.Json;

namespace Ecourier;

internal static class ResponseErrors
{
    internal static EcourierException Create(HttpResponseMessage response, byte[] body, string key)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return FromBody(response, document.RootElement, key);
        }
        catch (JsonException)
        {
            // A proxy can return an unreadable body for any error status.
            return FromBody(response, default, key);
        }
    }

    private static EcourierException FromBody(HttpResponseMessage response, JsonElement json, string key)
    {
        var status = (int)response.StatusCode;
        var message = Text(json, "message")?.Replace(key, "[redacted]", StringComparison.Ordinal)
            ?? $"Request failed with status {status}.";
        var code = Text(json, "code")?.Replace(key, "[redacted]", StringComparison.Ordinal);
        return status switch
        {
            400 => new BadRequestException(message, response, code),
            401 => new AuthenticationException(message, response, code),
            402 => new PaymentRequiredException(message, response, code),
            403 => new ForbiddenException(message, response, code),
            404 => new NotFoundException(message, response, code),
            410 => new GoneException(message, response, code),
            422 => new ValidationException(message, response, code, Fields(json, key)),
            424 => new FailedDependencyException(message, response, code),
            429 => new RateLimitExceededException(message, response, code),
            _ => new EcourierException(message, response, code),
        };
    }

    private static string? Text(JsonElement json, string name) =>
        json.ValueKind == JsonValueKind.Object && JsonText.TryGetProperty(json, name, out var value) &&
        value.ValueKind == JsonValueKind.String ? JsonText.Read(value) : null;

    private static Dictionary<string, IReadOnlyList<string>> Fields(JsonElement json, string key)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>();
        if (json.ValueKind != JsonValueKind.Object || !JsonText.TryGetProperty(json, "errors", out var fields) ||
            fields.ValueKind != JsonValueKind.Object)
        {
            return result;
        }

        foreach (var field in fields.EnumerateObject())
        {
            if (field.Value.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            var elements = field.Value.EnumerateArray().ToArray();
            if (elements.All(item => item.ValueKind == JsonValueKind.String))
            {
                result[JsonText.Name(field)] = elements.Select(item =>
                    JsonText.Read(item).Replace(key, "[redacted]", StringComparison.Ordinal)).ToArray();
            }
        }

        return result;
    }
}
