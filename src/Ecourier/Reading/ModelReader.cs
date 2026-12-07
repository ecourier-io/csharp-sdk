using System.Text.Json;

namespace Ecourier;

// Reads the fields of one JSON object into a model. Each model has a Read function that names its fields, and the
// compiler refuses one that leaves a required property out.
//
// A field that is absent and one that is null read the same. A method without Optional in its name is for a field
// that always has a value: it throws MissingResponseFieldException when the field is absent. The body of a webhook is
// read with historical set, since an event can be older than a field. Such a field then holds its default, and a
// list has no items.
internal readonly struct ModelReader
{
    private readonly JsonElement json;
    private readonly string dataClass;
    private readonly string prefix;
    private readonly bool historical;

    private ModelReader(JsonElement json, string dataClass, string prefix, bool historical)
    {
        this.json = json;
        this.dataClass = dataClass;
        this.prefix = prefix;
        this.historical = historical;
    }

    internal static T Read<T>(JsonElement json, string dataClass, Func<ModelReader, T> read, bool historical = false)
    {
        if (json.ValueKind != JsonValueKind.Object)
        {
            throw new UnreadableException($"{dataClass} is not an object.");
        }

        return read(new ModelReader(json, dataClass, "", historical));
    }

    internal string String(string field) => Required(field, out var value) ? Text(field, value) : null!;

    internal string? OptionalString(string field) => Present(field, out var value) ? Text(field, value) : null;

    internal bool Boolean(string field) => Required(field, out var value) && Flag(field, value);

    internal int Integer(string field) => Required(field, out var value) ? Number(field, value) : 0;

    internal int? OptionalInteger(string field) => Present(field, out var value) ? Number(field, value) : null;

    internal DateTimeOffset Timestamp(string field) => Required(field, out var value) ? Time(field, value) : default;

    internal DateTimeOffset? OptionalTimestamp(string field) =>
        Present(field, out var value) ? Time(field, value) : null;

    // An enum keeps the string it was sent, so a value this version does not know is no error.
    internal T Value<T>(string field, Func<string, T> make)
        where T : struct => Required(field, out var value) ? make(Text(field, value)) : default;

    internal T? OptionalValue<T>(string field, Func<string, T> make)
        where T : struct => Present(field, out var value) ? make(Text(field, value)) : null;

    internal T Object<T>(string field, Func<ModelReader, T> read)
        where T : class => Required(field, out var value) ? read(Child<T>(field, value, "an object")) : null!;

    internal T? OptionalObject<T>(string field, Func<ModelReader, T> read)
        where T : class => Present(field, out var value) ? read(Child<T>(field, value, "an object")) : null;

    internal IReadOnlyList<T> Objects<T>(string field, Func<ModelReader, T> read)
    {
        if (!Required(field, out var value))
        {
            return [];
        }

        var items = new T[Count(field, value)];
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            items[index++] = read(Child<T>(field, item, "a list of objects"));
        }

        return items;
    }

    internal IReadOnlyList<T> Values<T>(string field, Func<string, T> make)
        where T : struct
    {
        if (!Required(field, out var value))
        {
            return [];
        }

        var items = new T[Count(field, value)];
        var index = 0;
        foreach (var item in value.EnumerateArray())
        {
            items[index++] = make(item.ValueKind == JsonValueKind.String
                ? JsonText.Read(item)
                : throw Unreadable(field, "a list of strings"));
        }

        return items;
    }

    // An object that is part of the type being read, such as the meta of a page. Its fields are named by their
    // place, as meta.last_page, and belong to the same type.
    internal ModelReader Section(string field) =>
        OptionalSection(field) ?? throw new MissingResponseFieldException(dataClass, prefix + field);

    internal ModelReader? OptionalSection(string field)
    {
        if (!Present(field, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.Object
            ? new ModelReader(value, dataClass, $"{prefix}{field}.", historical)
            : throw Unreadable(field, "an object");
    }

    // The value as it was sent, for a field the SDK does not interpret. It has ValueKind Undefined when absent.
    internal JsonElement Raw(string field) => JsonText.TryGetProperty(json, field, out var value) ? value : default;

    internal UnreadableException Missing(string field) => new($"{dataClass}.{prefix}{field} is missing.");

    private bool Present(string field, out JsonElement value) =>
        JsonText.TryGetProperty(json, field, out value) && value.ValueKind != JsonValueKind.Null;

    private bool Required(string field, out JsonElement value)
    {
        if (Present(field, out value))
        {
            return true;
        }

        return historical ? false : throw new MissingResponseFieldException(dataClass, prefix + field);
    }

    private string Text(string field, JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? JsonText.Read(value) : throw Unreadable(field, "a string");

    private bool Flag(string field, JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw Unreadable(field, "a boolean"),
    };

    private int Number(string field, JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : throw Unreadable(field, "an integer");

    private DateTimeOffset Time(string field, JsonElement value) =>
        Ecourier.Timestamp.TryRead(Text(field, value), out var time) ? time : throw Unreadable(field, "a timestamp");

    private int Count(string field, JsonElement value) =>
        value.ValueKind == JsonValueKind.Array ? value.GetArrayLength() : throw Unreadable(field, "a list");

    // The nearest type with a name is the one a missing field is reported for.
    private ModelReader Child<T>(string field, JsonElement value, string expected) =>
        value.ValueKind == JsonValueKind.Object
            ? new ModelReader(value, typeof(T).Name, "", historical)
            : throw Unreadable(field, expected);

    // The message names the field and what it should hold, and never the value, which can be customer data.
    private UnreadableException Unreadable(string field, string expected) =>
        new($"{dataClass}.{prefix}{field} is not {expected}.");
}

// A body that is JSON and cannot be read as the type expected. The transport turns it into InvalidResponseException,
// and the webhook parser into ArgumentException.
internal sealed class UnreadableException(string message) : Exception(message);
