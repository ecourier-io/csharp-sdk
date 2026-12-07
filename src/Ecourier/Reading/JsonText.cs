using System.Text.Json;

namespace Ecourier;

// JsonDocument defers decoding strings and escaped property names until they are read.
internal static class JsonText
{
    internal static string Read(JsonElement value)
    {
        try
        {
            return value.GetString()!;
        }
        catch (InvalidOperationException) when (value.ValueKind == JsonValueKind.String)
        {
            throw new JsonException("A JSON string contains invalid Unicode.");
        }
    }

    internal static bool TryGetProperty(JsonElement json, string name, out JsonElement value)
    {
        try
        {
            return json.TryGetProperty(name, out value);
        }
        catch (InvalidOperationException) when (json.ValueKind == JsonValueKind.Object)
        {
            throw new JsonException("A JSON property name contains invalid Unicode.");
        }
    }

    internal static string Name(JsonProperty property)
    {
        try
        {
            return property.Name;
        }
        catch (InvalidOperationException failure) when (failure is not ObjectDisposedException)
        {
            throw new JsonException("A JSON property name contains invalid Unicode.");
        }
    }
}
