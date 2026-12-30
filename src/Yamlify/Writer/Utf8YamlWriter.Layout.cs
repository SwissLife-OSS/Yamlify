using System.Text;

namespace Yamlify;

public sealed partial class Utf8YamlWriter
{
    // Width of the "- ", "? " and ": " indicators. Entries of a collection that starts behind
    // an indicator are aligned with it, whatever the configured indent size is.
    private const int IndicatorWidth = 2;

    private void EnsureStreamStarted()
    {
        if (!_streamStarted)
        {
            WriteStreamStart();
        }
    }

    /// <summary>
    /// Writes everything that precedes a node in its parent, such as "- " or ", ".
    /// </summary>
    private void BeginNode()
    {
        if (_nodeStarted)
        {
            // The tag or anchor of this node has already done it.
            _nodeStarted = false;
            return;
        }

        EnsureStreamStarted();
        if (!_documentStarted)
        {
            WriteDocumentStart();
        }

        if (_depth == 0)
        {
            return;
        }

        ref var frame = ref _frames[_depth - 1];

        if (frame.IsMapping && frame.ExpectsValue)
        {
            frame.ExpectsValue = false;
            if (!frame.HasExplicitKey)
            {
                return;
            }

            if (frame.IsFlow)
            {
                WriteRaw((byte)' ');
            }
            else
            {
                StartBlockLine(frame.Indent);
            }

            WriteRaw(": "u8);
            _line = LineState.AfterIndicator;
            return;
        }

        WriteEntrySeparator(ref frame);

        if (frame.IsMapping)
        {
            WriteRaw("? "u8);
            frame.ExpectsValue = true;
            frame.HasExplicitKey = true;
        }
        else if (!frame.IsFlow)
        {
            WriteRaw("- "u8);
        }

        _line = LineState.AfterIndicator;
    }

    private void WriteEntrySeparator(ref WriterFrame frame)
    {
        if (!frame.IsFlow)
        {
            // The first entry of a collection that is nested in "- " or "? " stays on that line.
            if (frame.HasEntries || _line != LineState.AfterIndicator)
            {
                StartBlockLine(frame.Indent);
            }
        }
        else
        {
            CloseComment();
            if (frame.HasEntries)
            {
                WriteRaw(", "u8);
            }
        }

        frame.HasEntries = true;
    }

    private void StartBlockLine(int indent)
    {
        if (_line != LineState.Start)
        {
            WriteNewLine();
        }

        WriteIndent(indent);
    }

    /// <summary>
    /// Separates a value that is written on the current line from what precedes it.
    /// </summary>
    private void WriteInlineSeparator()
    {
        if (!CloseComment() && _line == LineState.NeedsSpace)
        {
            WriteRaw((byte)' ');
        }
    }

    /// <summary>
    /// Continues on a new line if the current one ends with a comment.
    /// </summary>
    private bool CloseComment()
    {
        if (!_commentOpen)
        {
            return false;
        }

        WriteNewLine();
        WriteIndent(ContinuationIndent());
        return true;
    }

    private int ContinuationIndent() => _depth == 0 ? _indentSize : _frames[_depth - 1].Indent + _indentSize;

    private void StartCollection(bool isMapping, CollectionStyle style)
    {
        BeginNode();

        var isFlow = IsInFlow || style == CollectionStyle.Flow || _options.PreferFlowStyle;
        var frame = new WriterFrame
        {
            IsMapping = isMapping,
            IsFlow = isFlow,
            Indent = GetCollectionIndent(isMapping, isFlow)
        };

        if (isFlow)
        {
            WriteInlineSeparator();
            WriteRaw(isMapping ? (byte)'{' : (byte)'[');
            _line = LineState.AfterIndicator;
        }

        if (_depth == _frames.Length)
        {
            Array.Resize(ref _frames, _frames.Length * 2);
        }

        _frames[_depth++] = frame;
    }

    private bool IsInFlow => _depth > 0 && _frames[_depth - 1].IsFlow;

    private int GetCollectionIndent(bool isMapping, bool isFlow)
    {
        if (_depth == 0)
        {
            return 0;
        }

        ref var parent = ref _frames[_depth - 1];
        if (isFlow)
        {
            return parent.Indent;
        }

        if (!parent.IsMapping || parent.HasExplicitKey)
        {
            return parent.Indent + IndicatorWidth;
        }

        return isMapping || _options.IndentSequenceItems
            ? parent.Indent + _indentSize
            : parent.Indent;
    }

    private void EndCollection(bool isMapping)
    {
        if (_depth == 0 || _frames[_depth - 1].IsMapping != isMapping)
        {
            throw new InvalidOperationException(
                $"The innermost open collection is not a {(isMapping ? "mapping" : "sequence")}.");
        }

        var frame = _frames[_depth - 1];
        _depth--;

        if (frame.IsFlow)
        {
            CloseComment();
            WriteRaw(isMapping ? (byte)'}' : (byte)']');
            _line = LineState.Complete;
        }
        else if (!frame.HasEntries)
        {
            // Block style has no representation for an empty collection; writing nothing would mean null.
            WriteInlineSeparator();
            WriteRaw(isMapping ? "{}"u8 : "[]"u8);
            _line = LineState.Complete;
        }
    }

    private void WriteIndent(int spaces)
    {
        if (spaces > 0)
        {
            _output.GetSpan(spaces)[..spaces].Fill((byte)' ');
            Advance(spaces);
        }
    }

    private void WriteNewLine()
    {
        WriteRaw(_options.NewLine.Length == 1 ? "\n"u8 : "\r\n"u8);
        _line = LineState.Start;
        _commentOpen = false;
    }

    private void WriteRaw(byte value)
    {
        _output.GetSpan(1)[0] = value;
        Advance(1);
    }

    private void WriteRaw(ReadOnlySpan<byte> bytes)
    {
        bytes.CopyTo(_output.GetSpan(bytes.Length));
        Advance(bytes.Length);
    }

    private void WriteText(ReadOnlySpan<char> text)
    {
        // Transcoding in blocks keeps the buffer requests small; a surrogate pair is never split.
        const int BlockLength = 1024;

        while (!text.IsEmpty)
        {
            var length = Math.Min(BlockLength, text.Length);
            if (length < text.Length && char.IsHighSurrogate(text[length - 1]))
            {
                length--;
            }

            var span = _output.GetSpan(Encoding.UTF8.GetMaxByteCount(length));
            Advance(Encoding.UTF8.GetBytes(text[..length], span));
            text = text[length..];
        }
    }

    private void Advance(int count)
    {
        _output.Advance(count);
        _bytesWritten += count;
    }
}
