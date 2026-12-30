using System.Buffers;

namespace Yamlify;

/// <summary>
/// Decides how a string can be presented so that it is read back unchanged and as a string.
/// </summary>
internal static class PlainScalarRules
{
    // Control characters, line separators, the byte order mark and non-characters. The tab is handled separately
    // because it is allowed in quoted and block scalars.
    private static readonly char[] UnprintableCharacters =
    [
        .. Enumerable.Range(0, 0x20).Where(c => c != '\t').Select(c => (char)c),
        .. Enumerable.Range(0x7F, 0x21).Select(c => (char)c),
        '\u2028', '\u2029', '\uFEFF', '\uFFFE', '\uFFFF'
    ];

    private static readonly SearchValues<char> Unprintable = SearchValues.Create(UnprintableCharacters);

    private static readonly SearchValues<char> UnprintableExceptNewLine
        = SearchValues.Create(UnprintableCharacters.Where(c => c != '\n').ToArray());

    private static readonly SearchValues<char> Escaped
        = SearchValues.Create([.. UnprintableCharacters, '\t', '"', '\\']);

    private static readonly SearchValues<char> NeverPlain = SearchValues.Create(":#\t");
    private static readonly SearchValues<char> NeverPlainInFlow = SearchValues.Create(",[]{}");

    // "yes", "no", "on" and "off" are strings in YAML 1.2, but YAML 1.1 parsers such as the one
    // used by Kubernetes read them as booleans.
    private static readonly HashSet<string>.AlternateLookup<ReadOnlySpan<char>> ReservedWords
        = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "~", "null", "true", "false", "yes", "no", "on", "off", "<<", "="
        }.GetAlternateLookup<ReadOnlySpan<char>>();

    public static bool NeedsEscaping(ReadOnlySpan<char> value, bool allowNewLine = false)
        => value.ContainsAny(allowNewLine ? UnprintableExceptNewLine : Unprintable);

    public static int IndexOfEscaped(ReadOnlySpan<char> value) => value.IndexOfAny(Escaped);

    public static bool CanWritePlain(ReadOnlySpan<char> value, bool inFlow)
    {
        if (value.IsEmpty || value[^1] == ' ')
        {
            return false;
        }

        if (value[0] is ' ' or '-' or '?' or ':' or ',' or '[' or ']' or '{' or '}'
            or '#' or '&' or '*' or '!' or '|' or '>' or '\'' or '"' or '%' or '@' or '`')
        {
            return false;
        }

        return !value.ContainsAny(NeverPlain)
            && !(inFlow && value.ContainsAny(NeverPlainInFlow))
            && !value.StartsWith("...")
            && !NeedsEscaping(value)
            && !ReservedWords.Contains(value)
            && !IsNumber(value);
    }

    /// <summary>
    /// Returns whether the value is a syntactically valid plain scalar, whatever type it is read back as.
    /// </summary>
    public static bool IsValidPlain(ReadOnlySpan<char> value, bool inFlow)
    {
        if (value.IsEmpty
            || value[0] is ' ' or '\t' or ',' or '[' or ']' or '{' or '}' or '#' or '&' or '*' or '!'
                or '|' or '>' or '\'' or '"' or '%' or '@' or '`'
            || value[^1] is ' ' or '\t' or ':')
        {
            return false;
        }

        // Behind these indicators, white space starts a nested node.
        if (value[0] is '-' or '?' or ':' && (value.Length == 1 || value[1] is ' ' or '\t'))
        {
            return false;
        }

        return !(inFlow && value.ContainsAny(NeverPlainInFlow))
            && value.IndexOf(": ") < 0
            && value.IndexOf(":\t") < 0
            && value.IndexOf(" #") < 0
            && value.IndexOf("\t#") < 0
            && !value.StartsWith("---")
            && !value.StartsWith("...")
            && !NeedsEscaping(value);
    }

    /// <summary>
    /// Returns whether a YAML 1.2 or YAML 1.1 parser may read the plain value as a number.
    /// </summary>
    private static bool IsNumber(ReadOnlySpan<char> value)
    {
        if (value[0] is '+' or '-')
        {
            value = value[1..];
        }

        if (value.StartsWith("0x"))
        {
            return !value[2..].ContainsAnyExcept("0123456789abcdefABCDEF_");
        }

        if (value.StartsWith("0o"))
        {
            return !value[2..].ContainsAnyExcept("01234567_");
        }

        if (value.StartsWith("0b"))
        {
            return !value[2..].ContainsAnyExcept("01_");
        }

        if (value.Equals(".inf", StringComparison.OrdinalIgnoreCase)
            || value.Equals(".nan", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (value is ['_', ..])
        {
            return false;
        }

        var digits = SkipDigits(ref value);
        if (value is ['.', ..])
        {
            value = value[1..];
            digits += SkipDigits(ref value);
        }

        if (digits == 0)
        {
            return false;
        }

        if (value is ['e' or 'E', ..])
        {
            value = value[1..];
            if (value is ['+' or '-', ..])
            {
                value = value[1..];
            }

            if (SkipDigits(ref value) == 0)
            {
                return false;
            }
        }

        return value.IsEmpty;
    }

    private static int SkipDigits(ref ReadOnlySpan<char> value)
    {
        var count = value.IndexOfAnyExcept("0123456789_");
        if (count < 0)
        {
            count = value.Length;
        }

        value = value[count..];
        return count;
    }
}
