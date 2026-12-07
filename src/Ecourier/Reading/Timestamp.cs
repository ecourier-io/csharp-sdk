using System.Globalization;
using System.Text.RegularExpressions;

namespace Ecourier;

internal static partial class Timestamp
{
    // The form is checked before .NET parses the value, since its parsers accept more than this form.
    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-5][0-9]" +
        @"(?:\.[0-9]{1,9})?(?:Z|[+-](?:[01][0-9]|2[0-3]):[0-5][0-9])\z")]
    private static partial Regex Form();

    internal static bool TryRead(string value, out DateTimeOffset time)
    {
        time = default;
        var text = value.AsSpan();

        // The form fixes where each part is, so the parts are read by their place and no part is copied out. The
        // date and the time are the first 19 characters, and the offset is the last one, Z, or the last six.
        if (!Form().IsMatch(text) || !DateTime.TryParseExact(text[..19], "yyyy-MM-dd'T'HH:mm:ss",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return false;
        }

        var zone = text[^1] == 'Z' ? 1 : 6;
        var ticks = local.Ticks + Fraction(text[19..^zone]) - Offset(text[^zone..]).Ticks;
        if (ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
        {
            return false;
        }

        time = new DateTimeOffset(ticks, TimeSpan.Zero);
        return true;
    }

    // The point and the digits after it, as ticks. A tick is 100 nanoseconds, so the first seven digits are kept.
    private static int Fraction(ReadOnlySpan<char> part)
    {
        var ticks = 0;
        for (var digit = 1; digit <= 7; digit++)
        {
            ticks = ticks * 10 + (digit < part.Length ? part[digit] - '0' : 0);
        }

        return ticks;
    }

    private static TimeSpan Offset(ReadOnlySpan<char> zone)
    {
        if (zone.Length == 1)
        {
            return TimeSpan.Zero;
        }

        var offset = new TimeSpan(int.Parse(zone[1..3], CultureInfo.InvariantCulture),
            int.Parse(zone[4..], CultureInfo.InvariantCulture), 0);
        return zone[0] == '-' ? -offset : offset;
    }
}
