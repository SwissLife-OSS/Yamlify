using System.Globalization;
using System.Text;

namespace Yamlify;

public sealed partial class Utf8YamlWriter
{
    // The largest indentation that a block scalar header can state explicitly.
    private const int MaxIndentationIndicator = 9;

    /// <summary>
    /// Writes a null value.
    /// </summary>
    public void WriteNull() => WriteToken("null"u8);

    /// <summary>
    /// Writes a boolean value.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteBoolean(bool value) => WriteToken(value ? "true"u8 : "false"u8);

    /// <summary>
    /// Writes an integer value.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteNumber(int value) => WriteFormattable(value);

    /// <summary>
    /// Writes a long integer value.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteNumber(long value) => WriteFormattable(value);

    /// <summary>
    /// Writes an unsigned long integer value.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteNumber(ulong value) => WriteFormattable(value);

    /// <summary>
    /// Writes a decimal value without loss of precision.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteNumber(decimal value) => WriteFormattable(value);

    /// <summary>
    /// Writes a single-precision floating-point value.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteNumber(float value)
    {
        if (float.IsFinite(value))
        {
            WriteFloat(value);
        }
        else
        {
            WriteNumber((double)value);
        }
    }

    /// <summary>
    /// Writes a double-precision floating-point value.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteNumber(double value)
    {
        if (double.IsFinite(value))
        {
            WriteFloat(value);
        }
        else
        {
            WriteToken(double.IsNaN(value) ? ".nan"u8 : value > 0 ? ".inf"u8 : "-.inf"u8);
        }
    }

    /// <summary>
    /// Writes a string value with automatic quoting if necessary.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteString(string? value) => WriteString(value, ScalarStyle.Any);

    /// <summary>
    /// Writes a string value with automatic quoting if necessary.
    /// </summary>
    /// <param name="value">The value to write.</param>
    public void WriteString(ReadOnlySpan<char> value) => WriteString(value, ScalarStyle.Any);

    /// <summary>
    /// Writes a string value in the given style.
    /// </summary>
    /// <param name="value">The value to write.</param>
    /// <param name="style">
    /// The style to use, or <see cref="ScalarStyle.Any"/> to use the configured style. A quoted style is used
    /// instead if the value cannot be represented in this style or would not be read back as a string.
    /// </param>
    public void WriteString(string? value, ScalarStyle style)
    {
        if (value is null)
        {
            WriteNull();
        }
        else
        {
            WriteString(value.AsSpan(), style);
        }
    }

    /// <summary>
    /// Writes a string value in the given style.
    /// </summary>
    /// <param name="value">The value to write.</param>
    /// <param name="style">
    /// The style to use, or <see cref="ScalarStyle.Any"/> to use the configured style. A quoted style is used
    /// instead if the value cannot be represented in this style or would not be read back as a string.
    /// </param>
    public void WriteString(ReadOnlySpan<char> value, ScalarStyle style)
    {
        var resolved = ResolveValueStyle(value, style);

        BeginNode();
        WriteInlineSeparator();

        if (resolved is ScalarStyle.Literal or ScalarStyle.Folded)
        {
            WriteBlockScalar(value, resolved);
            return;
        }

        WriteInlineScalar(value, resolved);
        _line = LineState.Complete;
    }

    /// <summary>
    /// Writes a literal block scalar.
    /// </summary>
    /// <param name="value">The multi-line string value.</param>
    public void WriteLiteralScalar(string value) => WriteString(value, ScalarStyle.Literal);

    /// <summary>
    /// Writes a folded block scalar.
    /// </summary>
    /// <param name="value">The multi-line string value.</param>
    public void WriteFoldedScalar(string value) => WriteString(value, ScalarStyle.Folded);

    /// <summary>
    /// Returns the style that keeps the type of a scalar, which <see cref="ScalarStyle.Plain"/> does not:
    /// it quotes a string that looks like a number.
    /// </summary>
    internal ScalarStyle GetPreservingStyle(ReadOnlySpan<char> value, ScalarStyle style)
        => style == ScalarStyle.Plain && PlainScalarRules.IsValidPlain(value, IsInFlow)
            ? ScalarStyle.Verbatim
            : style;

    private void WriteToken(ReadOnlySpan<byte> token)
    {
        BeginNode();
        WriteInlineSeparator();
        WriteRaw(token);
        _line = LineState.Complete;
    }

    private void WriteFormattable<T>(T value)
        where T : IUtf8SpanFormattable
    {
        // Large enough for the shortest round-trip form of every number type used here.
        Span<byte> buffer = stackalloc byte[64];
        value.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture);
        WriteToken(buffer[..written]);
    }

    private void WriteFloat<T>(T value)
        where T : IUtf8SpanFormattable
    {
        Span<byte> buffer = stackalloc byte[64];
        value.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture);
        if (_options.AlwaysWriteDecimalPoint && buffer[..written].IndexOfAny(".E"u8) < 0)
        {
            ".0"u8.CopyTo(buffer[written..]);
            written += 2;
        }

        WriteToken(buffer[..written]);
    }

    private ScalarStyle ResolveValueStyle(ReadOnlySpan<char> value, ScalarStyle style)
    {
        if (style == ScalarStyle.Any && _options.ScalarStyleSelector is { } selector)
        {
            style = selector(value);
        }

        if (style == ScalarStyle.Any)
        {
            style = _options.DefaultScalarStyle;
        }

        if (style == ScalarStyle.Any && value.Contains('\n'))
        {
            style = ScalarStyle.Literal;
        }

        if (style is ScalarStyle.Literal or ScalarStyle.Folded)
        {
            return CanWriteBlockScalar(value) ? style : ScalarStyle.DoubleQuoted;
        }

        return ResolveInlineStyle(value, style);
    }

    private ScalarStyle ResolveInlineStyle(ReadOnlySpan<char> value, ScalarStyle style)
    {
        if (style is ScalarStyle.Verbatim or ScalarStyle.DoubleQuoted)
        {
            return style;
        }

        if (style != ScalarStyle.SingleQuoted && PlainScalarRules.CanWritePlain(value, IsInFlow))
        {
            return ScalarStyle.Plain;
        }

        return PlainScalarRules.NeedsEscaping(value) ? ScalarStyle.DoubleQuoted : ScalarStyle.SingleQuoted;
    }

    private void WriteInlineScalar(ReadOnlySpan<char> value, ScalarStyle style)
    {
        switch (style)
        {
            case ScalarStyle.SingleQuoted:
                WriteSingleQuoted(value);
                break;

            case ScalarStyle.DoubleQuoted:
                WriteDoubleQuoted(value);
                break;

            default:
                WriteText(value);
                break;
        }
    }

    private void WriteSingleQuoted(ReadOnlySpan<char> value)
    {
        WriteRaw((byte)'\'');

        int index;
        while ((index = value.IndexOf('\'')) >= 0)
        {
            WriteText(value[..index]);
            WriteRaw("''"u8);
            value = value[(index + 1)..];
        }

        WriteText(value);
        WriteRaw((byte)'\'');
    }

    private void WriteDoubleQuoted(ReadOnlySpan<char> value)
    {
        WriteRaw((byte)'"');

        int index;
        while ((index = PlainScalarRules.IndexOfEscaped(value)) >= 0)
        {
            WriteText(value[..index]);
            WriteEscape(value[index]);
            value = value[(index + 1)..];
        }

        WriteText(value);
        WriteRaw((byte)'"');
    }

    private void WriteEscape(char c)
    {
        switch (c)
        {
            case '"': WriteRaw("\\\""u8); break;
            case '\\': WriteRaw("\\\\"u8); break;
            case '\0': WriteRaw("\\0"u8); break;
            case '\a': WriteRaw("\\a"u8); break;
            case '\b': WriteRaw("\\b"u8); break;
            case '\t': WriteRaw("\\t"u8); break;
            case '\n': WriteRaw("\\n"u8); break;
            case '\v': WriteRaw("\\v"u8); break;
            case '\f': WriteRaw("\\f"u8); break;
            case '\r': WriteRaw("\\r"u8); break;
            case '\e': WriteRaw("\\e"u8); break;
            default:
                Span<byte> escape = stackalloc byte[6];
                "\\u"u8.CopyTo(escape);
                ((ushort)c).TryFormat(escape[2..], out _, "X4", CultureInfo.InvariantCulture);
                WriteRaw(escape);
                break;
        }
    }

    private bool CanWriteBlockScalar(ReadOnlySpan<char> value)
    {
        // Without any visible content, the indentation of a block scalar is ambiguous.
        if (IsInFlow
            || value.TrimStart(" \n").IsEmpty
            || PlainScalarRules.NeedsEscaping(value, allowNewLine: true))
        {
            return false;
        }

        return !NeedsIndentationIndicator(value)
            || (_depth > 0 && GetBlockScalarIndent() - _frames[_depth - 1].Indent <= MaxIndentationIndicator);
    }

    private static bool NeedsIndentationIndicator(ReadOnlySpan<char> value) => value.TrimStart('\n')[0] == ' ';

    private int GetBlockScalarIndent() => _depth == 0 ? _indentSize : _frames[_depth - 1].Indent + _indentSize;

    private void WriteBlockScalar(ReadOnlySpan<char> value, ScalarStyle style)
    {
        var indent = GetBlockScalarIndent();
        var content = value.TrimEnd('\n');
        var trailingNewLines = value.Length - content.Length;

        WriteRaw(style == ScalarStyle.Literal ? (byte)'|' : (byte)'>');

        if (NeedsIndentationIndicator(value))
        {
            WriteRaw((byte)('0' + indent - _frames[_depth - 1].Indent));
        }

        if (trailingNewLines != 1)
        {
            WriteRaw(trailingNewLines == 0 ? (byte)'-' : (byte)'+');
        }

        WriteNewLine();

        var previousFolds = false;
        while (true)
        {
            var end = content.IndexOf('\n');
            var line = end < 0 ? content : content[..end];

            if (!line.IsEmpty)
            {
                // Folding turns a single line break between two text lines into a space, so it needs
                // an extra one. Lines that start with white space are not folded.
                var folds = line[0] is not (' ' or '\t');
                if (style == ScalarStyle.Folded && previousFolds && folds)
                {
                    WriteNewLine();
                }

                previousFolds = folds;
                WriteIndent(indent);
                WriteText(line);
            }

            if (end < 0)
            {
                break;
            }

            WriteNewLine();
            content = content[(end + 1)..];
        }

        _line = LineState.Complete;
        for (var i = 0; i < trailingNewLines; i++)
        {
            WriteNewLine();
        }
    }

    private void WriteTagText(string tag)
    {
        const string CorePrefix = "tag:yaml.org,2002:";

        if (tag == "!" || tag.StartsWith("!<", StringComparison.Ordinal))
        {
            WriteText(tag);
        }
        else if (tag.StartsWith(CorePrefix, StringComparison.Ordinal) && tag.Length > CorePrefix.Length)
        {
            WriteRaw("!!"u8);
            WriteTagSuffix(tag.AsSpan(CorePrefix.Length));
        }
        else if (tag.StartsWith("!!", StringComparison.Ordinal))
        {
            WriteRaw("!!"u8);
            WriteTagSuffix(tag.AsSpan(2));
        }
        else if (tag[0] == '!')
        {
            WriteRaw((byte)'!');
            WriteTagSuffix(tag.AsSpan(1));
        }
        else if (tag.Contains(':'))
        {
            WriteRaw("!<"u8);
            WriteText(tag);
            WriteRaw((byte)'>');
        }
        else
        {
            WriteRaw((byte)'!');
            WriteTagSuffix(tag);
        }
    }

    private void WriteTagSuffix(ReadOnlySpan<char> suffix)
    {
        Span<byte> utf8 = stackalloc byte[4];
        Span<byte> escape = stackalloc byte[3];
        escape[0] = (byte)'%';

        foreach (var rune in suffix.EnumerateRunes())
        {
            var length = rune.EncodeToUtf8(utf8);
            foreach (var unit in utf8[..length])
            {
                if (char.IsAsciiLetterOrDigit((char)unit) || "-#;/?:@&=+$_.~*'()"u8.Contains(unit))
                {
                    WriteRaw(unit);
                    continue;
                }

                unit.TryFormat(escape[1..], out _, "X2", CultureInfo.InvariantCulture);
                WriteRaw(escape);
            }
        }
    }
}
