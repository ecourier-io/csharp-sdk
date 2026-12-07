using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Ecourier.Tests.Conformance;

// How what a fixture expects is held against what the SDK did.
internal static partial class Comparison
{
    // Fails for a field of a fixture that the runner does not know, so that none is skipped without a word.
    internal static void Keys(JsonNode? data, string allowed, string path)
    {
        var known = allowed.Split(' ');
        foreach (var (name, _) in data!.AsObject())
        {
            if (!known.Contains(name))
            {
                throw new Mismatch(path.Length == 0 ? name : $"{path}.{name}", "unrecognised field");
            }
        }
    }

    // Fails at the first value that differs. A field the fixture does not name is not compared, and a field the
    // SDK's result does not have is null.
    internal static void Compare(JsonNode? expected, JsonNode? actual, string path) =>
        Compare(JsonSerializer.SerializeToElement(expected), JsonSerializer.SerializeToElement(actual), path);

    // Whether two JSON values are the same: in every field, and with a whole number unlike one with a fraction.
    internal static bool Same(JsonElement first, JsonElement second) => Kind(first) == Kind(second) &&
        Kind(first) switch
        {
            JsonValueKind.Object => first.EnumerateObject().Count() == second.EnumerateObject().Count() &&
                first.EnumerateObject().All(field => second.TryGetProperty(field.Name, out var other) &&
                    Same(field.Value, other)),
            JsonValueKind.Array => first.GetArrayLength() == second.GetArrayLength() &&
                first.EnumerateArray().Zip(second.EnumerateArray()).All(pair => Same(pair.First, pair.Second)),
            JsonValueKind.String => first.GetString() == second.GetString(),
            JsonValueKind.Number => SameNumber(first.GetRawText(), second.GetRawText()),
            _ => true,
        };

    private static void Compare(JsonElement expected, JsonElement actual, string path)
    {
        var kinds = (Kind(expected), Kind(actual));
        if (kinds is (JsonValueKind.Object, JsonValueKind.Object))
        {
            foreach (var field in expected.EnumerateObject())
            {
                Compare(field.Value, actual.TryGetProperty(field.Name, out var held) ? held : default,
                    $"{path}.{field.Name}");
            }
        }
        else if (kinds is (JsonValueKind.Array, JsonValueKind.Array) &&
            expected.GetArrayLength() == actual.GetArrayLength())
        {
            foreach (var (index, item) in expected.EnumerateArray().Index())
            {
                Compare(item, actual[index], $"{path}[{index}]");
            }
        }
        else if (!SameInstant(expected, actual) && !Same(expected, actual))
        {
            throw new Mismatch(path, $"expected {Text(expected)}, received {Text(actual)}");
        }
    }

    // A field that is not there has no kind of its own, and is held as null.
    private static JsonValueKind Kind(JsonElement value) =>
        value.ValueKind == JsonValueKind.Undefined ? JsonValueKind.Null : value.ValueKind;

    private static string Text(JsonElement value) => Kind(value) == JsonValueKind.Null ? "null" : value.GetRawText();

    private static bool SameNumber(string first, string second)
    {
        return first.AsSpan().ContainsAny(".eE") == second.AsSpan().ContainsAny(".eE") &&
            DecimalParts(first) == DecimalParts(second);
    }

    // Keep digits and scale separate so even a large exponent costs only as much as its written representation.
    private static (BigInteger Digits, BigInteger Exponent) DecimalParts(string number)
    {
        var parts = number.Split(['e', 'E'], 2);
        var exponent = parts.Length == 2 ? BigInteger.Parse(parts[1], CultureInfo.InvariantCulture) : BigInteger.Zero;
        var mantissa = parts[0].Split('.', 2);
        var fraction = mantissa.Length == 2 ? mantissa[1] : "";
        var digits = mantissa[0] + fraction;
        var significant = digits.TrimEnd('0');
        if (significant is "" or "-")
        {
            return (0, 0);
        }

        return (BigInteger.Parse(significant, CultureInfo.InvariantCulture),
            exponent - fraction.Length + (digits.Length - significant.Length));
    }

    // Two timestamps are the same when they name the same millisecond, however each one writes its offset.
    private static bool SameInstant(JsonElement expected, JsonElement actual) =>
        expected.ValueKind == JsonValueKind.String && actual.ValueKind == JsonValueKind.String &&
        Instant(expected.GetString()!) is { } time && time == Instant(actual.GetString()!);

    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}T(?:[01][0-9]|2[0-3]):[0-5][0-9]:[0-5][0-9]" +
        @"(?:\.(?<fraction>[0-9]{1,9}))?(?<zone>Z|[+-](?:[01][0-9]|2[0-3]):[0-5][0-9])\z")]
    private static partial Regex Timestamp();

    private static long? Instant(string value)
    {
        var match = Timestamp().Match(value);
        if (!match.Success || !DateTime.TryParseExact(value.AsSpan(0, 19), "yyyy-MM-dd'T'HH:mm:ss",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return null;
        }

        var fraction = match.Groups["fraction"].Value.PadRight(3, '0')[..3];
        var milliseconds = local.Ticks / TimeSpan.TicksPerMillisecond
            + int.Parse(fraction, CultureInfo.InvariantCulture);
        var zone = match.Groups["zone"].Value;
        if (zone == "Z")
        {
            return milliseconds;
        }

        // DateTimeOffset cannot hold offsets beyond 14 hours. Compare UTC milliseconds directly.
        var offset = TimeSpan.ParseExact(zone.AsSpan(1), @"hh\:mm", CultureInfo.InvariantCulture);
        var shift = offset.Ticks / TimeSpan.TicksPerMillisecond;
        return zone[0] == '+' ? milliseconds - shift : milliseconds + shift;
    }
}
