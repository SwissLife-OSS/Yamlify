namespace Yamlify;

public ref partial struct Utf8YamlReader
{
    private readonly bool AtEnd => _consumed >= _buffer.Length;

    private readonly int Column => _consumed - _lineStart;

    private static bool IsLineBreak(byte b) => b is (byte)'\n' or (byte)'\r';

    private static bool IsBlank(byte b) => b is (byte)' ' or (byte)'\t';

    private static bool IsFlowIndicator(byte b) =>
        b is (byte)',' or (byte)'[' or (byte)']' or (byte)'{' or (byte)'}';

    private readonly bool IsLineEnd(int index) => index >= _buffer.Length || IsLineBreak(_buffer[index]);

    private readonly bool IsBlankOrEnd(int index) => IsLineEnd(index) || IsBlank(_buffer[index]);

    private readonly bool IsSeparator(int index, bool flow)
        => IsBlankOrEnd(index) || (flow && IsFlowIndicator(_buffer[index]));

    /// <summary>
    /// Whether the current byte is the given indicator ('-', '?' or ':') and not the start of a plain scalar.
    /// </summary>
    private readonly bool IsIndicator(char indicator, bool flow = false)
        => !AtEnd && _buffer[_consumed] == indicator && IsSeparator(_consumed + 1, flow);

    private readonly bool IsDocumentMarker(ReadOnlySpan<byte> marker)
        => Column == 0 && _buffer[_consumed..].StartsWith(marker) && IsBlankOrEnd(_consumed + marker.Length);

    private readonly bool IsAnyDocumentMarker() => IsDocumentMarker("---"u8) || IsDocumentMarker("..."u8);

    private readonly bool CanStartPlainScalar(int index, bool flow) => _buffer[index] switch
    {
        (byte)'-' or (byte)'?' or (byte)':' => !IsSeparator(index + 1, flow),
        (byte)',' or (byte)'[' or (byte)']' or (byte)'{' or (byte)'}' or (byte)'#' or (byte)'&' or (byte)'*'
            or (byte)'!' or (byte)'|' or (byte)'>' or (byte)'\'' or (byte)'"' or (byte)'%' or (byte)'@'
            or (byte)'`' => false,
        _ => !IsBlankOrEnd(index)
    };

    private void ConsumeLineBreak()
    {
        if (_buffer[_consumed] == '\r' && _consumed + 1 < _buffer.Length && _buffer[_consumed + 1] == '\n')
        {
            _consumed++;
        }

        _consumed++;
        _line++;
        _lineStart = _consumed;
    }

    private void SkipBlanks()
    {
        while (!AtEnd && IsBlank(_buffer[_consumed]))
        {
            _consumed++;
        }
    }

    private void SkipToLineEnd()
    {
        while (!IsLineEnd(_consumed))
        {
            _consumed++;
        }
    }

    /// <summary>
    /// Skips blanks, line breaks and comments, and marks the position reached as the start of the next token.
    /// </summary>
    private void SkipTrivia()
    {
        while (!AtEnd)
        {
            var b = _buffer[_consumed];
            if (IsBlank(b))
            {
                _consumed++;
            }
            else if (IsLineBreak(b))
            {
                ConsumeLineBreak();
            }
            else if (b == '#' && (Column == 0 || IsBlank(_buffer[_consumed - 1])))
            {
                SkipToLineEnd();
            }
            else
            {
                break;
            }
        }

        _tokenStart = Position;
    }

    /// <summary>
    /// Skips trivia inside a flow collection, where the content has to stay inside the enclosing block node.
    /// </summary>
    private void SkipFlowTrivia()
    {
        var line = _line;
        SkipTrivia();

        if (AtEnd)
        {
            throw Error("Unexpected end of input in flow content");
        }

        if (line == _line)
        {
            return;
        }

        if (IsAnyDocumentMarker())
        {
            throw Error("Document markers are not allowed inside flow content");
        }

        // Closing brackets at the indentation of the parent are not strictly valid, but very common.
        if (CountIndentation() <= _top.Indent && _buffer[_consumed] is not ((byte)']' or (byte)'}'))
        {
            throw Error("Flow content must be indented more than its parent");
        }
    }

    /// <summary>
    /// Counts the spaces at the start of the current line. Tabs never count as indentation.
    /// </summary>
    private readonly int CountIndentation()
    {
        var index = _lineStart;
        while (index < _buffer.Length && _buffer[index] == ' ')
        {
            index++;
        }

        return index - _lineStart;
    }

    private readonly void ValidateBlockIndentation()
    {
        for (var index = _consumed - 1; index >= _lineStart && IsBlank(_buffer[index]); index--)
        {
            if (_buffer[index] == '\t')
            {
                throw Error("Tabs are not allowed for indentation in YAML");
            }
        }
    }

    private void ValidateEndOfLine()
    {
        var end = _consumed;
        while (end < _buffer.Length && IsBlank(_buffer[end]))
        {
            end++;
        }

        if (IsLineEnd(end) || (_buffer[end] == '#' && end > _consumed))
        {
            return;
        }

        _consumed = end;
        throw Error(_buffer[end] == ':'
            ? "Mapping values are not allowed here"
            : "Unexpected content after the end of a value");
    }

    /// <summary>
    /// Looks ahead on the current line for a node followed by ':' without consuming anything.
    /// </summary>
    private readonly bool IsImplicitKey(bool flow)
    {
        var index = _consumed;

        while (index < _buffer.Length && _buffer[index] is (byte)'&' or (byte)'!')
        {
            index = SkipBlanksFrom(SkipProperty(index));
        }

        if (IsLineEnd(index))
        {
            return false;
        }

        if (_buffer[index] == ':' && IsSeparator(index + 1, flow))
        {
            return true;
        }

        switch (_buffer[index])
        {
            case (byte)'*':
                return IsValueIndicatorAt(SkipBlanksFrom(SkipProperty(index)), flow, adjacent: false);

            case (byte)'"' or (byte)'\'':
                index = SkipQuotedOnLine(index);
                return index >= 0 && IsValueIndicatorAt(SkipBlanksFrom(index), flow, adjacent: flow);

            case (byte)'[' or (byte)'{':
                index = SkipFlowCollectionOnLine(index);
                return index >= 0 && IsValueIndicatorAt(SkipBlanksFrom(index), flow, adjacent: flow);
        }

        if (!CanStartPlainScalar(index, flow))
        {
            return false;
        }

        for (; !IsLineEnd(index); index++)
        {
            var b = _buffer[index];
            if (b == ':' && IsSeparator(index + 1, flow))
            {
                return true;
            }

            if ((flow && IsFlowIndicator(b)) || (b == '#' && IsBlank(_buffer[index - 1])))
            {
                return false;
            }
        }

        return false;
    }

    private readonly bool IsValueIndicatorAt(int index, bool flow, bool adjacent)
        => index < _buffer.Length && _buffer[index] == ':' && (adjacent || IsSeparator(index + 1, flow));

    private readonly int SkipBlanksFrom(int index)
    {
        while (index < _buffer.Length && IsBlank(_buffer[index]))
        {
            index++;
        }

        return index;
    }

    /// <summary>
    /// Returns the index after an anchor, alias or tag.
    /// </summary>
    private readonly int SkipProperty(int index)
    {
        if (_buffer[index] == '!' && index + 1 < _buffer.Length && _buffer[index + 1] == '<')
        {
            while (!IsLineEnd(index))
            {
                if (_buffer[index++] == '>')
                {
                    break;
                }
            }

            return index;
        }

        while (!IsSeparator(index, flow: true))
        {
            index++;
        }

        return index;
    }

    /// <summary>
    /// Returns the index after a quoted scalar, or -1 if it does not end on the current line.
    /// </summary>
    private readonly int SkipQuotedOnLine(int index)
    {
        var quote = _buffer[index++];
        for (; !IsLineEnd(index); index++)
        {
            if (_buffer[index] == '\\' && quote == '"')
            {
                index++;
                if (IsLineEnd(index))
                {
                    return -1;
                }
            }
            else if (_buffer[index] == quote)
            {
                if (quote != '\'' || index + 1 >= _buffer.Length || _buffer[index + 1] != quote)
                {
                    return index + 1;
                }

                index++;
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns the index after a flow collection, or -1 if it does not end on the current line.
    /// </summary>
    private readonly int SkipFlowCollectionOnLine(int index)
    {
        var depth = 0;

        // Quotes only have a meaning where a node starts, "a'b" is a plain scalar.
        var atNodeStart = true;

        while (!IsLineEnd(index))
        {
            var b = _buffer[index];
            switch (b)
            {
                case (byte)'[' or (byte)'{':
                    depth++;
                    atNodeStart = true;
                    break;

                case (byte)']' or (byte)'}':
                    if (--depth == 0)
                    {
                        return index + 1;
                    }

                    atNodeStart = false;
                    break;

                case (byte)',':
                    atNodeStart = true;
                    break;

                case (byte)'"' or (byte)'\'' when atNodeStart:
                    index = SkipQuotedOnLine(index);
                    if (index < 0)
                    {
                        return -1;
                    }

                    if (index < _buffer.Length && _buffer[index] == ':')
                    {
                        index++;
                    }
                    else
                    {
                        atNodeStart = false;
                    }

                    continue;

                case (byte)'&' or (byte)'!' when atNodeStart:
                    index = SkipProperty(index);
                    continue;

                case (byte)'#' when IsBlank(_buffer[index - 1]):
                    return -1;

                case (byte)':' or (byte)'?' when IsSeparator(index + 1, flow: true):
                    atNodeStart = true;
                    break;

                default:
                    atNodeStart &= IsBlank(b);
                    break;
            }

            index++;
        }

        return -1;
    }
}
