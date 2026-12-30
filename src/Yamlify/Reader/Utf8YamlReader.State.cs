using System.Runtime.CompilerServices;

namespace Yamlify;

public ref partial struct Utf8YamlReader
{
    private const int InlineFrameCount = 64;

    private enum ReaderStage : byte
    {
        StreamStart,
        BetweenDocuments,
        InDocument,
        Finished
    }

    private enum FrameKind : byte
    {
        Document,
        BlockMapping,
        BlockSequence,
        FlowMapping,
        FlowSequence,

        /// <summary>A mapping with a single entry and no braces inside a flow sequence, as in <c>[a: b]</c>.</summary>
        FlowPair
    }

    private enum FramePhase : byte
    {
        Entry,
        EntryAfterComma,
        Value,
        ExplicitValue,
        AfterEntry
    }

    private struct Frame
    {
        /// <summary>
        /// The column of a block collection. Flow collections store the indentation of the
        /// enclosing block node, which their continuation lines have to exceed.
        /// </summary>
        public int Indent;
        public FrameKind Kind;
        public FramePhase Phase;
    }

    [InlineArray(InlineFrameCount)]
    private struct InlineFrames
    {
        private Frame _first;
    }

    // Frames beyond the inline storage live in an immutable list, so that a copy of the reader
    // never shares mutable state with the original.
    private sealed record OverflowFrame(Frame Frame, OverflowFrame? Previous);

    private sealed record TagHandle(string Handle, string Prefix, TagHandle? Previous);

    [Flags]
    private enum NodeContext : byte
    {
        None = 0,
        Flow = 1,

        /// <summary>The node is an implicit block mapping key and has to fit on one line.</summary>
        ImplicitKey = 2,

        /// <summary>A block collection may start on the current line.</summary>
        CompactCollection = 4,

        /// <summary>A block sequence may start at the indentation of the parent mapping.</summary>
        SequenceAtParentIndent = 8,
        HasAnchor = 16,
        HasTag = 32,
        HasProperties = HasAnchor | HasTag
    }

    private void Push(FrameKind kind, int indent, FramePhase phase = FramePhase.Entry)
    {
        if (_frameCount < InlineFrameCount)
        {
            _frames[_frameCount] = _top;
        }
        else
        {
            _overflow = new OverflowFrame(_top, _overflow);
        }

        _frameCount++;
        _top = new Frame { Indent = indent, Kind = kind, Phase = phase };
    }

    private void Pop()
    {
        _frameCount--;
        if (_frameCount < InlineFrameCount)
        {
            _top = _frames[_frameCount];
        }
        else
        {
            _top = _overflow!.Frame;
            _overflow = _overflow.Previous;
        }
    }

    private bool StartCollection(FrameKind kind, int indent, FramePhase phase = FramePhase.Entry)
    {
        if (_currentDepth >= _options.MaxDepth)
        {
            throw new MaxRecursionDepthExceededException(_options.MaxDepth, _currentDepth + 1, Position);
        }

        Push(kind, indent, phase);
        _currentDepth++;
        _collectionStyle = kind is FrameKind.BlockMapping or FrameKind.BlockSequence
            ? CollectionStyle.Block
            : CollectionStyle.Flow;
        return Emit(IsSequence(kind) ? YamlTokenType.SequenceStart : YamlTokenType.MappingStart);
    }

    private bool EndCollection()
    {
        var kind = _top.Kind;
        Pop();
        _currentDepth--;

        if (kind is FrameKind.FlowMapping or FrameKind.FlowSequence && IsBlockValueComplete())
        {
            ValidateEndOfLine();
        }

        return Emit(IsSequence(kind) ? YamlTokenType.SequenceEnd : YamlTokenType.MappingEnd);
    }

    private static bool IsSequence(FrameKind kind) => kind is FrameKind.BlockSequence or FrameKind.FlowSequence;

    /// <summary>
    /// Whether the node that just ended is a block node other than an implicit key, which is followed by ':'.
    /// </summary>
    private readonly bool IsBlockValueComplete() => _top.Kind switch
    {
        FrameKind.Document or FrameKind.BlockSequence => true,
        FrameKind.BlockMapping => _top.Phase != FramePhase.Value,
        _ => false
    };

    private bool Emit(YamlTokenType tokenType)
    {
        _tokenType = tokenType;
        return true;
    }

    private bool EmitEmptyScalar()
    {
        _valueSpan = default;
        _scalarStyle = ScalarStyle.Plain;
        return Emit(YamlTokenType.Scalar);
    }

    private bool EmitScalar(int start, int end, ScalarStyle style)
    {
        _valueSpan = _buffer[start..end];
        _scalarStyle = style;
        return Emit(YamlTokenType.Scalar);
    }

    private readonly YamlException Error(string message) => new(message, Position);
}
