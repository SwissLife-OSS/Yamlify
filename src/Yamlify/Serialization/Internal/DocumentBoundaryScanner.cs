namespace Yamlify.Serialization;

/// <summary>
/// Finds the end of the first document in a stream, without parsing it.
/// </summary>
/// <remarks>
/// This only needs to look at the start of each line: YAML does not allow <c>---</c> and <c>...</c> there as content,
/// not even inside quotes or block scalars. The scanner continues where it stopped when more bytes are available.
/// </remarks>
internal struct DocumentBoundaryScanner
{
    // Enough to recognize a marker together with the blank or line break after it.
    private const int MarkerLength = 4;

    private int _lineStart;
    private int _searched;
    private LineState _lineState;
    private bool _hasDirectives;
    private bool _inDocument;

    private enum LineState
    {
        Unknown,
        Known,
        EndsDocument
    }

    private static ReadOnlySpan<byte> ByteOrderMark => [0xEF, 0xBB, 0xBF];

    /// <summary>
    /// Looks for the end of the first document.
    /// </summary>
    /// <param name="bytes">
    /// The bytes from the start of the document. They have to begin with those of the previous call, unless it
    /// returned <c>true</c>.
    /// </param>
    /// <param name="isFinalBlock">Whether the stream has no more bytes.</param>
    /// <param name="length">
    /// The length of the document, including directives before and a <c>...</c> marker after it. The part can also
    /// consist of only comments.
    /// </param>
    /// <returns><c>false</c> if more bytes are needed, or if there are none left in the final block.</returns>
    public bool TryFindEnd(ReadOnlySpan<byte> bytes, bool isFinalBlock, out int length)
    {
        while (true)
        {
            if (_lineState == LineState.Unknown)
            {
                var line = bytes[_lineStart..];
                if (line.IsEmpty && isFinalBlock)
                {
                    return EndAt(bytes.Length, out length);
                }

                if (line.Length < MarkerLength && !isFinalBlock)
                {
                    length = 0;
                    return false;
                }

                if (_inDocument)
                {
                    if (IsMarker(line, "---"u8))
                    {
                        return EndAt(_lineStart, out length);
                    }

                    _lineState = IsMarker(line, "..."u8) ? LineState.EndsDocument : LineState.Known;
                }
                else if (!_hasDirectives && line.StartsWith(ByteOrderMark))
                {
                    _lineStart += ByteOrderMark.Length;
                    continue;
                }
                else if (!TryReadPrologueLine(line, isFinalBlock))
                {
                    length = 0;
                    return false;
                }
            }

            if (!TryFindNextLine(bytes, isFinalBlock, out var nextLine))
            {
                length = 0;
                return false;
            }

            if (_lineState == LineState.EndsDocument)
            {
                return EndAt(nextLine, out length);
            }

            _lineStart = _searched = nextLine;
            _lineState = LineState.Unknown;
        }
    }

    /// <summary>
    /// Reads a line before the content of a document, where a <c>---</c> marker starts the document instead of
    /// ending it.
    /// </summary>
    /// <returns><c>false</c> if more bytes are needed.</returns>
    private bool TryReadPrologueLine(ReadOnlySpan<byte> line, bool isFinalBlock)
    {
        if (IsMarker(line, "..."u8))
        {
            _lineState = LineState.EndsDocument;
            return true;
        }

        if (line[0] == '%')
        {
            _hasDirectives = true;
        }
        else
        {
            var content = line.IndexOfAnyExcept((byte)' ', (byte)'\t');
            if (content < 0 && !isFinalBlock)
            {
                return false;
            }

            _inDocument = content >= 0 && line[content] is not ((byte)'#' or (byte)'\n' or (byte)'\r');
        }

        _lineState = LineState.Known;
        return true;
    }

    private bool TryFindNextLine(ReadOnlySpan<byte> bytes, bool isFinalBlock, out int nextLine)
    {
        _searched = Math.Max(_searched, _lineStart);
        var index = bytes[_searched..].IndexOfAny((byte)'\n', (byte)'\r');
        if (index < 0)
        {
            _searched = nextLine = bytes.Length;
            return isFinalBlock;
        }

        _searched += index;
        nextLine = _searched + 1;
        if (bytes[_searched] == '\r')
        {
            if (nextLine == bytes.Length)
            {
                // A line feed that belongs to this line break may still follow.
                return isFinalBlock;
            }

            if (bytes[nextLine] == '\n')
            {
                nextLine++;
            }
        }

        return true;
    }

    private bool EndAt(int end, out int length)
    {
        this = default;
        length = end;
        return end > 0;
    }

    private static bool IsMarker(ReadOnlySpan<byte> line, ReadOnlySpan<byte> marker)
        => line.StartsWith(marker)
            && (line.Length == marker.Length
                || line[marker.Length] is (byte)' ' or (byte)'\t' or (byte)'\n' or (byte)'\r');
}
