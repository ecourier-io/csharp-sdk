using System.Net.Http.Headers;
using System.Text;

namespace Ecourier.Tests.Conformance;

// One part of a multipart body: the name of its field, the name of its file where it has one, and its content.
internal sealed record FormPart(string Name, string? FileName, byte[] Content)
{
    // The parts of a request's body. A body that is not multipart has none.
    internal static IEnumerable<FormPart> Of(Received request)
    {
        if (!MediaTypeHeaderValue.TryParse(request.Header("Content-Type"), out var media) ||
            media.Parameters.FirstOrDefault(parameter => parameter.Name == "boundary")?.Value is not { } boundary)
        {
            yield break;
        }

        // A part is between two boundaries: a line break, its headers, an empty line, its content, a line break.
        // The server read the body one character for each byte, so the content is turned back the same way.
        var pieces = request.Body.Split("--" + boundary.Trim('"')).Skip(1);
        foreach (var piece in pieces.TakeWhile(piece => !piece.StartsWith("--", StringComparison.Ordinal)))
        {
            var end = piece.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            var header = piece[..end].Split("\r\n").First(line =>
                line.StartsWith("Content-Disposition:", StringComparison.OrdinalIgnoreCase));
            var disposition = ContentDispositionHeaderValue.Parse(header[(header.IndexOf(':') + 1)..]);
            yield return new FormPart(disposition.Name?.Trim('"') ?? "",
                (disposition.FileNameStar ?? disposition.FileName)?.Trim('"'),
                Encoding.Latin1.GetBytes(piece[(end + 4)..^2]));
        }
    }
}
