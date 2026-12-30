using System.Buffers.Text;
using System.Collections.Immutable;
using System.Text;

namespace Yamlify;

/// <summary>
/// A high-performance, low-allocation, forward-only reader for UTF-8 encoded YAML text.
/// </summary>
/// <remarks>
/// <para>
/// This reader is a ref struct and operates directly on a <see cref="ReadOnlySpan{T}"/> of bytes.
/// </para>
/// <para>
/// The reader implements the YAML 1.2 specification for parsing YAML streams.
/// </para>
/// </remarks>
public ref partial struct Utf8YamlReader
{
    private readonly ReadOnlySpan<byte> _buffer;
    private readonly bool _isFinalBlock;
    private readonly YamlReaderOptions _options;

    private int _consumed;
    private int _line;
    private int _lineStart;
    private int _currentDepth;
    private readonly long _totalConsumed;

    private YamlTokenType _tokenType;
    private ScalarStyle _scalarStyle;
    private CollectionStyle _collectionStyle;
    private ReadOnlySpan<byte> _valueSpan;
    private string? _resolvedTag;
    private Mark _tokenStart;

    // Header of the current block scalar, needed to decode its value.
    private int _blockIndent;
    private ChompingIndicator _chomping;

    private ReaderStage _stage;
    private NodeContext _rootContext;
    private bool _hasDirectives;
    private bool _hasVersionDirective;
    private TagHandle? _tagHandles;

    // The open collections. The innermost one is kept outside of the stack.
    private Frame _top;
    private InlineFrames _frames;
    private OverflowFrame? _overflow;
    private int _frameCount;

    // Set after an anchor or a tag, which are reported before the node they belong to.
    private bool _hasPendingNode;
    private int _pendingIndent;
    private NodeContext _pendingContext;

    private bool _resolvesNodes;
    private string? _nodeTag;
    private int _readCount;

    private ImmutableDictionary<string, AnchoredNode>? _anchors;
    private AliasReturn? _aliasReturn;
    private MergeScope? _mergeScope;
    private long _aliasExpansion;

    /// <summary>
    /// Gets the type of the last processed token.
    /// </summary>
    public readonly YamlTokenType TokenType => _tokenType;

    /// <summary>
    /// Gets the current depth of nesting (sequences and mappings).
    /// </summary>
    public readonly int CurrentDepth => _currentDepth;

    /// <summary>
    /// Gets the total number of bytes consumed so far.
    /// </summary>
    public readonly long BytesConsumed => _totalConsumed + _consumed;

    /// <summary>
    /// Gets the current position within the input.
    /// </summary>
    public readonly Mark Position => new(_totalConsumed + _consumed, _line, _consumed - _lineStart + 1);

    /// <summary>
    /// Gets the position where the current token started.
    /// </summary>
    public readonly Mark TokenStart => _tokenStart;

    /// <summary>
    /// Gets a value indicating whether the current token has a value.
    /// </summary>
    public readonly bool HasValueSequence => false;

    /// <summary>
    /// Gets the raw UTF-8 bytes of the current token's value.
    /// </summary>
    public readonly ReadOnlySpan<byte> ValueSpan => _valueSpan;

    /// <summary>
    /// Gets the scalar style of the current scalar token.
    /// </summary>
    public readonly ScalarStyle ScalarStyle => _scalarStyle;

    /// <summary>
    /// Gets the collection style of the current collection token.
    /// </summary>
    public readonly CollectionStyle CollectionStyle => _collectionStyle;

    /// <summary>
    /// Gets a value indicating whether this is the final block of input.
    /// </summary>
    public readonly bool IsFinalBlock => _isFinalBlock;

    /// <summary>
    /// Initializes a new instance of the <see cref="Utf8YamlReader"/> struct.
    /// </summary>
    /// <param name="yamlData">The UTF-8 encoded YAML data to read.</param>
    /// <param name="options">Options for reading.</param>
    public Utf8YamlReader(ReadOnlySpan<byte> yamlData, YamlReaderOptions options = default)
        : this(yamlData, isFinalBlock: true, new YamlReaderState(options))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Utf8YamlReader"/> struct for streaming scenarios.
    /// </summary>
    /// <param name="yamlData">The UTF-8 encoded YAML data to read.</param>
    /// <param name="isFinalBlock">Whether this is the final block of data.</param>
    /// <param name="state">The reader state from a previous read operation.</param>
    public Utf8YamlReader(ReadOnlySpan<byte> yamlData, bool isFinalBlock, YamlReaderState state)
    {
        _buffer = yamlData;
        _isFinalBlock = isFinalBlock;
        _options = state.Options.MaxDepth == 0 ? YamlReaderOptions.Default : state.Options;

        _consumed = 0;
        _line = state.Line == 0 ? 1 : state.Line;
        _lineStart = 0;
        _currentDepth = state.CurrentDepth;
        _totalConsumed = state.BytesConsumed;

        _tokenType = YamlTokenType.None;
        _scalarStyle = ScalarStyle.Any;
        _collectionStyle = CollectionStyle.Any;

        _valueSpan = default;

        _stage = state.InStreamContext ? ReaderStage.BetweenDocuments : ReaderStage.StreamStart;
    }

    /// <summary>
    /// Gets the current state for resumption in streaming scenarios.
    /// </summary>
    public readonly YamlReaderState CurrentState
    {
        get
        {
            return new YamlReaderState(_options)
            {
                CurrentDepth = _currentDepth,
                BytesConsumed = _totalConsumed + _consumed,
                Line = _line,
                Column = _consumed - _lineStart + 1,
                InStreamContext = _stage != ReaderStage.StreamStart,
                InDocumentContext = _stage == ReaderStage.InDocument
            };
        }
    }

    /// <summary>
    /// Reads the next token from the input.
    /// </summary>
    /// <returns><c>true</c> if a token was read; <c>false</c> if the end of input was reached.</returns>
    /// <exception cref="YamlException">Thrown when the input contains invalid YAML.</exception>
    public bool Read()
    {
        _readCount++;

        // Aliases and merges are read to their end, even if the reader does not resolve nodes any more.
        if (!_resolvesNodes && _aliasReturn is null && _mergeScope is null)
        {
            return ReadToken();
        }

        _nodeTag = null;
        return ReadToken() && MoveToContent();
    }

    /// <summary>
    /// Gets how often <see cref="Read"/> was called. The position does not tell whether the reader moved, because
    /// two aliases in a row can refer to the same node.
    /// </summary>
    internal readonly int ReadCount => _readCount;

    /// <summary>
    /// Gets the tag of the current node, see <see cref="ResolvesNodes"/>.
    /// </summary>
    internal readonly string? NodeTag => _nodeTag;

    /// <summary>
    /// Gets or sets whether <see cref="Read"/> only reports the content of nodes: It steps over anchors and tags and
    /// replaces aliases by the node they refer to. Converters expect a value at the current position and would
    /// neither recognize these tokens nor move past them.
    /// </summary>
    /// <remarks>
    /// Aliases can only refer to anchors that were read while this property was set.
    /// </remarks>
    internal bool ResolvesNodes
    {
        readonly get => _resolvesNodes;
        set
        {
            _resolvesNodes = value;
            if (value && _tokenType is (YamlTokenType.Anchor or YamlTokenType.Tag or YamlTokenType.Alias))
            {
                _nodeTag = null;
                MoveToContent();
            }
        }
    }

    private bool ReadToken()
    {
        _valueSpan = default;
        _resolvedTag = null;
        _scalarStyle = ScalarStyle.Any;
        _collectionStyle = CollectionStyle.Any;

        if (!_isFinalBlock)
        {
            SkipTrivia();
            if (AtEnd)
            {
                return false;
            }
        }

        if (_hasPendingNode)
        {
            return ReadPendingNode();
        }

        return _stage switch
        {
            ReaderStage.StreamStart => ReadStreamStart(),
            ReaderStage.BetweenDocuments => ReadDocumentStart(),
            ReaderStage.InDocument => _top.Kind switch
            {
                FrameKind.BlockMapping => ReadBlockMapping(),
                FrameKind.BlockSequence => ReadBlockSequence(),
                FrameKind.FlowMapping => ReadFlowMapping(),
                FrameKind.FlowSequence => ReadFlowSequence(),
                FrameKind.FlowPair => ReadFlowPair(),
                _ => ReadDocumentContent()
            },
            _ => false
        };
    }

    /// <summary>
    /// Gets the value of the current scalar, alias, anchor or tag as a string.
    /// </summary>
    /// <remarks>
    /// Scalars are returned with escape sequences decoded and lines folded. Tags are returned with their handle
    /// resolved, so <c>!!str</c> becomes <c>tag:yaml.org,2002:str</c>. Use <see cref="ValueSpan"/> for the text
    /// as it was written.
    /// </remarks>
    /// <returns>The value, or null if the current token does not have one.</returns>
    public readonly string? GetString() => _tokenType switch
    {
        YamlTokenType.Scalar => DecodeScalar(),
        YamlTokenType.Alias or YamlTokenType.Anchor => Encoding.UTF8.GetString(_valueSpan),
        YamlTokenType.Tag => _resolvedTag,
        _ => null
    };

    /// <summary>
    /// Attempts to parse the current scalar as an Int32.
    /// </summary>
    /// <param name="value">The parsed value.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public readonly bool TryGetInt32(out int value)
    {
        value = 0;
        if (_tokenType != YamlTokenType.Scalar || _valueSpan.IsEmpty)
        {
            return false;
        }

        if (!TryParseInteger(out var integer) || integer is < int.MinValue or > int.MaxValue)
        {
            return false;
        }

        value = (int)integer;
        return true;
    }

    /// <summary>
    /// Attempts to parse the current scalar as an Int64.
    /// </summary>
    /// <param name="value">The parsed value.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public readonly bool TryGetInt64(out long value)
    {
        value = 0;
        if (_tokenType != YamlTokenType.Scalar || _valueSpan.IsEmpty)
        {
            return false;
        }

        return TryParseInteger(out value);
    }

    /// <summary>
    /// Attempts to parse the current scalar as a Double.
    /// </summary>
    /// <param name="value">The parsed value.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public readonly bool TryGetDouble(out double value)
    {
        value = 0;
        if (_tokenType != YamlTokenType.Scalar || _valueSpan.IsEmpty)
        {
            return false;
        }

        // Handle special YAML float values
        if (TryMatchSpecialFloat(out value))
        {
            return true;
        }

        if (Utf8Parser.TryParse(_valueSpan, out double number, out var consumed) && consumed == _valueSpan.Length)
        {
            value = number;
            return true;
        }

        if (TryParseInteger(out var integer))
        {
            value = integer;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Attempts to parse the current scalar as a Boolean.
    /// </summary>
    /// <param name="value">The parsed value.</param>
    /// <returns><c>true</c> if parsing succeeded; otherwise, <c>false</c>.</returns>
    public readonly bool TryGetBoolean(out bool value)
    {
        value = false;
        if (_tokenType != YamlTokenType.Scalar || _valueSpan.IsEmpty)
        {
            return false;
        }

        // YAML Core Schema boolean patterns
        return TryMatchBoolean(out value);
    }

    /// <summary>
    /// Gets a value indicating whether the current scalar represents null.
    /// </summary>
    /// <remarks>
    /// This returns true for:
    /// - YAML null values: null, Null, NULL, ~
    /// - Empty unquoted scalars
    ///
    /// This returns false for:
    /// - Quoted strings like "" or '' (empty quoted strings are intentional empty strings)
    /// - Quoted strings like "null" (the literal string "null", not a null value)
    /// </remarks>
    /// <returns><c>true</c> if the value is null; otherwise, <c>false</c>.</returns>
    public readonly bool IsNull()
    {
        if (_tokenType != YamlTokenType.Scalar)
        {
            return false;
        }

        // Quoted strings are never null - even empty quoted strings are intentional empty strings
        if (_scalarStyle == ScalarStyle.SingleQuoted || _scalarStyle == ScalarStyle.DoubleQuoted)
        {
            return false;
        }

        if (_valueSpan.IsEmpty)
        {
            return true;
        }

        return IsNullValue(_valueSpan);
    }

    /// <summary>
    /// Skips the current token and all its children (for collections).
    /// After Skip() returns, the reader is positioned at the token AFTER the skipped content.
    /// </summary>
    public void Skip()
    {
        while (_tokenType is YamlTokenType.Anchor or YamlTokenType.Tag)
        {
            Read();
        }

        if (_tokenType is YamlTokenType.MappingStart or YamlTokenType.SequenceStart)
        {
            int depth = _currentDepth;
            while (Read() && _currentDepth >= depth)
            {
                // Keep reading until we exit the current depth
            }
            // After the while loop, we're at the end marker (MappingEnd/SequenceEnd).
            // Advance past it so the caller doesn't confuse it with their parent's end marker.
            Read();
        }
        else if (_tokenType is YamlTokenType.Scalar
                 or YamlTokenType.Alias
                 or YamlTokenType.MappingEnd
                 or YamlTokenType.SequenceEnd)
        {
            // For scalar values (including nulls), and end markers that shouldn't be
            // at current position, advance to the next token to prevent infinite loops
            // when converters call Skip() on unexpected token types
            Read();
        }
        // For other tokens (None, DocumentStart, DocumentEnd), do nothing
    }
}
