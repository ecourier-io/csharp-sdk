using System.Buffers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Ecourier.Tests.Conformance;

// Reads a fixture. A fixture is YAML that holds what JSON can hold, so it is read into the tree JSON is read into.
internal static partial class Yaml
{
    private static readonly string[] True = ["true", "True", "TRUE", "yes", "Yes", "YES", "on", "On", "ON"];
    private static readonly string[] False = ["false", "False", "FALSE", "no", "No", "NO", "off", "Off", "OFF"];

    internal static JsonObject Read(string path)
    {
        using var reader = new StreamReader(path);
        var yaml = new YamlStream();
        yaml.Load(reader);
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer))
        {
            Write(json, yaml.Documents[0].RootNode);
        }

        return JsonNode.Parse(buffer.WrittenSpan)!.AsObject();
    }

    // A number as JSON writes it. A number keeps its text, so that 1 and 1.0 still differ when they are compared.
    [GeneratedRegex(@"^[-+]?(?:0|[1-9][0-9]*)(?:\.[0-9]+(?:[eE][-+][0-9]+)?)?\z")]
    private static partial Regex Number();

    // What YAML 1.1 reads as a number, a time, or a key of its own, and JSON cannot hold in that form. No fixture
    // has one. A fixture that gets one is refused here, and not read as text.
    [GeneratedRegex(@"^(?:[-+]?(?:0b[01_]+|0[0-7_]+|0x[0-9a-fA-F_]+|[1-9][0-9_]*(?::[0-5]?[0-9])*)" +
        @"|[-+]?[0-9][0-9_]*(?::[0-5]?[0-9])*\.[0-9_]*(?:[eE][-+][0-9]+)?|\.[0-9][0-9_]*(?:[eE][-+][0-9]+)?" +
        @"|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN)|[0-9]{4}-[0-9]{2}-[0-9]{2}" +
        @"|[0-9]{4}-[0-9]{1,2}-[0-9]{1,2}(?:[Tt]|[ \t]+)[0-9]{1,2}:[0-9]{2}:[0-9]{2}.*|<<|=)\z")]
    private static partial Regex NotJson();

    private static void Write(Utf8JsonWriter json, YamlNode node)
    {
        if (node is YamlMappingNode mapping)
        {
            json.WriteStartObject();
            foreach (var (name, value) in mapping.Children)
            {
                json.WritePropertyName(((YamlScalarNode)name).Value!);
                Write(json, value);
            }

            json.WriteEndObject();
        }
        else if (node is YamlSequenceNode sequence)
        {
            json.WriteStartArray();
            foreach (var item in sequence.Children)
            {
                Write(json, item);
            }

            json.WriteEndArray();
        }
        else
        {
            Scalar(json, (YamlScalarNode)node);
        }
    }

    private static void Scalar(Utf8JsonWriter json, YamlScalarNode scalar)
    {
        var text = scalar.Value!;
        if (scalar.Style != ScalarStyle.Plain)
        {
            json.WriteStringValue(text);
        }
        else if (text is "" or "~" or "null" or "Null" or "NULL")
        {
            json.WriteNullValue();
        }
        else if (True.Contains(text) || False.Contains(text))
        {
            json.WriteBooleanValue(True.Contains(text));
        }
        else if (Number().IsMatch(text))
        {
            json.WriteRawValue(text.TrimStart('+'));
        }
        else if (NotJson().IsMatch(text))
        {
            throw new NotSupportedException($"A fixture has a value that is not JSON: {text}");
        }
        else
        {
            json.WriteStringValue(text);
        }
    }
}
