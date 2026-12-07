using System.Globalization;
using System.Text;

namespace Ecourier;

// JSON and multipart encoders replace unpaired UTF-16 surrogates. Reject them before encoding request text.
// The path is tracked during the write and formatted only if a string cannot be sent.
internal sealed class RequestText(string? argument)
{
    private readonly List<(string Field, int? Index)> parents = [];

    internal void Enter(string field, int? index) => parents.Add((field, index));

    internal void Leave() => parents.RemoveAt(parents.Count - 1);

    internal string Required(string field, string? value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(Path(field, null));
        }

        Check(field, value);
        return value;
    }

    internal void Check(string field, string? value, int? index = null)
    {
        var remaining = value.AsSpan();
        int next;
        while ((next = remaining.IndexOfAnyInRange('\uD800', '\uDFFF')) >= 0)
        {
            remaining = remaining[next..];
            if (remaining.Length < 2 || !char.IsSurrogatePair(remaining[0], remaining[1]))
            {
                throw new ArgumentException("The text contains an unpaired UTF-16 surrogate.", Path(field, index));
            }

            remaining = remaining[2..];
        }
    }

    private string Path(string field, int? index)
    {
        var path = new StringBuilder(argument);
        foreach (var parent in parents)
        {
            Append(path, parent.Field, parent.Index);
        }

        Append(path, field, index);
        return path.ToString();
    }

    private static void Append(StringBuilder path, string field, int? index)
    {
        // A body assembled from multiple parameters starts with their names. Model properties use PascalCase.
        if (path.Length == 0)
        {
            path.Append(field);
        }
        else
        {
            path.Append('.');
            foreach (var word in field.Split('_'))
            {
                path.Append(char.ToUpperInvariant(word[0])).Append(word.AsSpan(1));
            }
        }

        if (index.HasValue)
        {
            path.Append(CultureInfo.InvariantCulture, $"[{index.Value}]");
        }
    }
}
