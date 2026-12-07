using System.Globalization;
using System.Text.Json;

namespace Ecourier;

// Writes the fields of a model into one JSON object. Each request model has a Write function that names its fields.
//
// A null is written as JSON null. A field that the caller never set is not written at all: its line starts with
// When, which takes the flag the property's initializer sets.
internal readonly struct ModelWriter
{
    private readonly Utf8JsonWriter json;
    private readonly RequestText text;
    private readonly bool writes;

    internal ModelWriter(Utf8JsonWriter json, string? argument) : this(json, new RequestText(argument), true) { }

    private ModelWriter(Utf8JsonWriter json, RequestText text, bool writes)
    {
        this.json = json;
        this.text = text;
        this.writes = writes;
    }

    internal void Write<T>(T value, Action<ModelWriter, T> write)
    {
        json.WriteStartObject();
        write(this, value);
        json.WriteEndObject();
    }

    internal ModelWriter When(bool set) => new(json, text, writes && set);

    internal void String(string field, string? value)
    {
        if (writes)
        {
            text.Check(field, value);
            json.WriteString(field, value);
        }
    }

    internal void Boolean(string field, bool value)
    {
        if (writes)
        {
            json.WriteBoolean(field, value);
        }
    }

    internal void Integer(string field, int? value)
    {
        if (Starts(field, value.HasValue))
        {
            json.WriteNumberValue(value.GetValueOrDefault());
        }
    }

    internal void Date(string field, DateOnly? value)
    {
        if (Starts(field, value.HasValue))
        {
            json.WriteStringValue(value.GetValueOrDefault().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
    }

    // An enum is sent as the string it holds.
    internal void Value<T>(string field, T value)
        where T : struct => String(field, value.ToString());

    internal void Values<T>(string field, IReadOnlyList<T>? values)
        where T : struct
    {
        if (!Starts(field, values is not null))
        {
            return;
        }

        json.WriteStartArray();
        var index = 0;
        foreach (var value in values!)
        {
            var item = value.ToString();
            text.Check(field, item, index++);
            json.WriteStringValue(item);
        }

        json.WriteEndArray();
    }

    internal void Object<T>(string field, T? value, Action<ModelWriter, T> write)
        where T : class
    {
        if (Starts(field, value is not null))
        {
            WriteNested(field, null, value!, write);
        }
    }

    internal void Objects<T>(string field, IReadOnlyList<T>? values, Action<ModelWriter, T> write)
        where T : class
    {
        if (!Starts(field, values is not null))
        {
            return;
        }

        json.WriteStartArray();
        var index = 0;
        foreach (var value in values!)
        {
            if (value is null)
            {
                json.WriteNullValue();
            }
            else
            {
                WriteNested(field, index, value, write);
            }

            index++;
        }

        json.WriteEndArray();
    }

    // Writes the name of a field, and null for a value that is null. True when the caller writes the value.
    private bool Starts(string field, bool hasValue)
    {
        if (!writes)
        {
            return false;
        }

        if (hasValue)
        {
            json.WritePropertyName(field);
        }
        else
        {
            json.WriteNull(field);
        }

        return hasValue;
    }

    private void WriteNested<T>(string field, int? index, T value, Action<ModelWriter, T> write)
    {
        text.Enter(field, index);
        try
        {
            Write(value, write);
        }
        finally
        {
            text.Leave();
        }
    }
}
