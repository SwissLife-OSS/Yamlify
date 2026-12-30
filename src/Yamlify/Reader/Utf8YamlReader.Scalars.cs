using System.Buffers;
using System.Text;

namespace Yamlify;

public ref partial struct Utf8YamlReader
{
    private const int StackBufferSize = 256;

    private void ScanPlainScalar(bool flow, bool singleLine, int parentIndent)
    {
        var start = _consumed;
        var end = start;
        var endLine = _line;
        var endLineStart = _lineStart;

        while (true)
        {
            var isTerminated = false;
            for (; !IsLineEnd(_consumed); _consumed++)
            {
                var b = _buffer[_consumed];
                if ((b == ':' && IsSeparator(_consumed + 1, flow))
                    || (flow && IsFlowIndicator(b))
                    || (b == '#' && _consumed > start && IsBlank(_buffer[_consumed - 1])))
                {
                    isTerminated = true;
                    break;
                }

                if (!IsBlank(b))
                {
                    end = _consumed + 1;
                    endLine = _line;
                    endLineStart = _lineStart;
                }
            }

            if (isTerminated || singleLine || AtEnd)
            {
                break;
            }

            SkipBlankLines();

            if (AtEnd
                || IsAnyDocumentMarker()
                || CountIndentation() <= parentIndent
                || _buffer[_consumed] == '#')
            {
                break;
            }
        }

        // Trailing blanks and comments are not part of the scalar and are read again as trivia.
        _consumed = end;
        _line = endLine;
        _lineStart = endLineStart;
        EmitScalar(start, end, ScalarStyle.Plain);
    }

    private void SkipBlankLines()
    {
        while (!AtEnd && IsLineBreak(_buffer[_consumed]))
        {
            ConsumeLineBreak();
            SkipBlanks();
        }
    }

    private void ScanQuotedScalar(ScalarStyle style, int parentIndent)
    {
        var quote = _buffer[_consumed];
        var start = ++_consumed;

        while (true)
        {
            if (AtEnd)
            {
                throw Error("Unterminated quoted scalar");
            }

            var b = _buffer[_consumed];
            if (b == quote)
            {
                if (style == ScalarStyle.DoubleQuoted
                    || _consumed + 1 >= _buffer.Length
                    || _buffer[_consumed + 1] != quote)
                {
                    break;
                }

                _consumed += 2;
            }
            else if (b == '\\' && style == ScalarStyle.DoubleQuoted)
            {
                _consumed++;
                ValidateEscape();
            }
            else if (IsLineBreak(b))
            {
                SkipBlankLines();

                if (AtEnd)
                {
                    throw Error("Unterminated quoted scalar");
                }

                if (IsAnyDocumentMarker())
                {
                    throw Error("Document markers are not allowed inside a quoted scalar");
                }

                if (CountIndentation() <= parentIndent)
                {
                    throw Error("A quoted scalar must be indented more than its parent");
                }
            }
            else
            {
                _consumed++;
            }
        }

        EmitScalar(start, _consumed, style);
        _consumed++;
    }

    /// <summary>
    /// Validates and skips the characters after a backslash. An escaped line break is left to the caller.
    /// </summary>
    private void ValidateEscape()
    {
        if (IsLineEnd(_consumed))
        {
            return;
        }

        var digits = _buffer[_consumed] switch
        {
            (byte)'x' => 2,
            (byte)'u' => 4,
            (byte)'U' => 8,
            _ => 0
        };

        if (digits == 0)
        {
            if (!"0abt\tnvfre \"/\\N_LP"u8.Contains(_buffer[_consumed]))
            {
                throw Error($"Invalid escape sequence '\\{(char)_buffer[_consumed]}'");
            }

            _consumed++;
            return;
        }

        _consumed++;
        if (_consumed + digits > _buffer.Length
            || _buffer.Slice(_consumed, digits).ContainsAnyExcept("0123456789abcdefABCDEF"u8)
            || ParseHex(_buffer.Slice(_consumed, digits)) > 0x10FFFF)
        {
            throw Error("Invalid hexadecimal escape sequence");
        }

        _consumed += digits;
    }

    private static uint ParseHex(ReadOnlySpan<byte> digits)
    {
        var value = 0u;
        foreach (var digit in digits)
        {
            value = (value << 4) | (uint)(digit <= '9' ? digit - '0' : (digit | 0x20) - 'a' + 10);
        }

        return value;
    }

    private bool ScanBlockScalar(ScalarStyle style, int parentIndent)
    {
        _consumed++;
        _chomping = ChompingIndicator.Clip;
        var explicitIndent = 0;
        var hasChomping = false;

        for (; !IsBlankOrEnd(_consumed); _consumed++)
        {
            var b = _buffer[_consumed];
            if (b is (byte)'+' or (byte)'-' && !hasChomping)
            {
                hasChomping = true;
                _chomping = b == '+' ? ChompingIndicator.Keep : ChompingIndicator.Strip;
            }
            else if (b is >= (byte)'1' and <= (byte)'9' && explicitIndent == 0)
            {
                explicitIndent = b - '0';
            }
            else
            {
                throw Error("Invalid block scalar header");
            }
        }

        ValidateEndOfLine();
        SkipToLineEnd();
        if (!AtEnd)
        {
            ConsumeLineBreak();
        }

        _blockIndent = explicitIndent > 0
            ? Math.Max(parentIndent, 0) + explicitIndent
            : DetectBlockIndent(parentIndent);

        var start = _consumed;
        while (!AtEnd && !IsAnyDocumentMarker())
        {
            var indent = CountIndentation();
            if (indent < _blockIndent && !IsLineEnd(_consumed + indent))
            {
                if (_buffer[_consumed + indent] == '\t')
                {
                    throw Error("Tabs are not allowed for indentation in YAML");
                }

                break;
            }

            SkipToLineEnd();
            if (!AtEnd)
            {
                ConsumeLineBreak();
            }
        }

        return EmitScalar(start, _consumed, style);
    }

    private readonly int DetectBlockIndent(int parentIndent)
    {
        var index = _consumed;
        var longestBlankLine = 0;

        while (index < _buffer.Length)
        {
            var lineStart = index;
            while (index < _buffer.Length && _buffer[index] == ' ')
            {
                index++;
            }

            var indent = index - lineStart;
            if (!IsLineEnd(index))
            {
                if (indent <= parentIndent)
                {
                    break;
                }

                if (longestBlankLine > indent)
                {
                    throw Error("Leading blank lines of a block scalar must not be indented more than its content");
                }

                return indent;
            }

            longestBlankLine = Math.Max(longestBlankLine, indent);
            while (index < _buffer.Length && IsLineBreak(_buffer[index]))
            {
                index++;
            }
        }

        return Math.Max(longestBlankLine, parentIndent + 1);
    }

    private readonly string DecodeScalar()
    {
        var needsDecoding = _scalarStyle switch
        {
            ScalarStyle.Literal or ScalarStyle.Folded => true,
            ScalarStyle.DoubleQuoted => _valueSpan.IndexOfAny((byte)'\\', (byte)'\n', (byte)'\r') >= 0,
            ScalarStyle.SingleQuoted => _valueSpan.IndexOfAny((byte)'\'', (byte)'\n', (byte)'\r') >= 0,
            _ => _valueSpan.IndexOfAny((byte)'\n', (byte)'\r') >= 0
        };

        if (!needsDecoding)
        {
            return Encoding.UTF8.GetString(_valueSpan);
        }

        // Only "\L" and "\P" grow, from two to three bytes, and a block scalar can gain a final line break.
        var maxLength = _valueSpan.Length + (_valueSpan.Length / 2) + 1;
        byte[]? rented = null;
        var output = maxLength <= StackBufferSize
            ? stackalloc byte[StackBufferSize]
            : rented = ArrayPool<byte>.Shared.Rent(maxLength);

        try
        {
            var length = _scalarStyle is ScalarStyle.Literal or ScalarStyle.Folded
                ? DecodeBlockScalar(output)
                : DecodeFlowScalar(output);
            return Encoding.UTF8.GetString(output[..length]);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }

    private readonly int DecodeFlowScalar(Span<byte> output)
    {
        var input = _valueSpan;
        var length = 0;

        // Blanks before a line break are dropped, unless they were written as escape sequences.
        var protectedLength = 0;

        for (var index = 0; index < input.Length;)
        {
            var b = input[index];
            if (IsLineBreak(b))
            {
                while (length > protectedLength && IsBlank(output[length - 1]))
                {
                    length--;
                }

                var breaks = SkipFoldedLineBreaks(input, ref index);
                length = AppendFoldedBreaks(output, length, breaks - 1, foldToSpace: breaks == 1);
            }
            else if (b == '\\' && _scalarStyle == ScalarStyle.DoubleQuoted)
            {
                index++;
                if (IsLineBreak(input[index]))
                {
                    var breaks = SkipFoldedLineBreaks(input, ref index);
                    length = AppendFoldedBreaks(output, length, breaks - 1, foldToSpace: false);
                }
                else
                {
                    length += DecodeEscape(input, ref index, output[length..]);
                }

                protectedLength = length;
            }
            else
            {
                output[length++] = b;
                index += b == '\'' && _scalarStyle == ScalarStyle.SingleQuoted ? 2 : 1;
            }
        }

        return length;
    }

    private static int SkipFoldedLineBreaks(ReadOnlySpan<byte> input, ref int index)
    {
        var breaks = 0;
        while (index < input.Length && IsLineBreak(input[index]))
        {
            index += LineBreakLength(input, index);
            breaks++;

            while (index < input.Length && IsBlank(input[index]))
            {
                index++;
            }
        }

        return breaks;
    }

    private static int LineBreakLength(ReadOnlySpan<byte> input, int index)
        => input[index] == '\r' && index + 1 < input.Length && input[index + 1] == '\n' ? 2 : 1;

    private static int AppendFoldedBreaks(Span<byte> output, int length, int breaks, bool foldToSpace)
    {
        if (foldToSpace)
        {
            output[length++] = (byte)' ';
        }

        output.Slice(length, breaks).Fill((byte)'\n');
        return length + breaks;
    }

    private static int DecodeEscape(ReadOnlySpan<byte> input, ref int index, Span<byte> output)
    {
        var escape = input[index++];
        var digits = escape switch
        {
            (byte)'x' => 2,
            (byte)'u' => 4,
            (byte)'U' => 8,
            _ => 0
        };

        uint codePoint;
        if (digits == 0)
        {
            codePoint = escape switch
            {
                (byte)'0' => '\0',
                (byte)'a' => '\a',
                (byte)'b' => '\b',
                (byte)'t' => '\t',
                (byte)'n' => '\n',
                (byte)'v' => '\v',
                (byte)'f' => '\f',
                (byte)'r' => '\r',
                (byte)'e' => 0x1B,
                (byte)'N' => 0x85,
                (byte)'_' => 0xA0,
                (byte)'L' => 0x2028,
                (byte)'P' => 0x2029,
                _ => escape
            };
        }
        else
        {
            codePoint = ParseHex(input.Slice(index, digits));
            index += digits;

            // JSON writes characters outside the basic plane as two escaped surrogates.
            if (codePoint is >= 0xD800 and <= 0xDBFF
                && index + 6 <= input.Length
                && input[index] == '\\'
                && input[index + 1] == 'u'
                && ParseHex(input.Slice(index + 2, 4)) is >= 0xDC00 and <= 0xDFFF and var low)
            {
                codePoint = 0x10000 + ((codePoint - 0xD800) << 10) + (low - 0xDC00);
                index += 6;
            }
        }

        return (Rune.TryCreate(codePoint, out var rune) ? rune : Rune.ReplacementChar).EncodeToUtf8(output);
    }

    private readonly int DecodeBlockScalar(Span<byte> output)
    {
        var input = _valueSpan;
        var length = 0;
        var hasContent = false;
        var previousStartsWithBlank = false;
        var emptyLines = 0;

        for (var index = 0; index < input.Length;)
        {
            var lineStart = index;
            while (index < input.Length && index - lineStart < _blockIndent && input[index] == ' ')
            {
                index++;
            }

            var remaining = input[index..];
            var lineLength = remaining.IndexOfAny((byte)'\n', (byte)'\r');
            var hasLineBreak = lineLength >= 0;
            var line = hasLineBreak ? remaining[..lineLength] : remaining;

            index += line.Length;
            if (hasLineBreak)
            {
                index += LineBreakLength(input, index);
            }

            if (line.IsEmpty)
            {
                emptyLines++;
                continue;
            }

            // Folding joins lines, except next to lines that start with a blank.
            var startsWithBlank = IsBlank(line[0]);
            if (hasContent)
            {
                if (_scalarStyle == ScalarStyle.Literal || previousStartsWithBlank || startsWithBlank)
                {
                    output[length++] = (byte)'\n';
                }
                else if (emptyLines == 0)
                {
                    output[length++] = (byte)' ';
                }
            }

            length = AppendFoldedBreaks(output, length, emptyLines, foldToSpace: false);
            line.CopyTo(output[length..]);
            length += line.Length;
            emptyLines = 0;
            hasContent = true;
            previousStartsWithBlank = startsWithBlank;
        }

        if (hasContent && _chomping != ChompingIndicator.Strip)
        {
            output[length++] = (byte)'\n';
        }

        return _chomping == ChompingIndicator.Keep
            ? AppendFoldedBreaks(output, length, emptyLines, foldToSpace: false)
            : length;
    }
}
