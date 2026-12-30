using System.Buffers;
using Yamlify.Nodes;

namespace Yamlify;

/// <summary>
/// A high-performance, forward-only writer for UTF-8 encoded YAML text.
/// </summary>
/// <remarks>
/// <para>
/// This writer writes directly to an <see cref="IBufferWriter{T}"/> for optimal performance.
/// </para>
/// <para>
/// The writer produces YAML 1.2 compliant output, except for values that are written with
/// <see cref="ScalarStyle.Verbatim"/>.
/// </para>
/// </remarks>
public sealed partial class Utf8YamlWriter : IDisposable
{
    // YAML limits a key without the "? " indicator to 1024 characters. An escape sequence takes up to six.
    private const int MaxImplicitKeyLength = 1024;
    private const int MaxEscapeLength = 6;

    private readonly IBufferWriter<byte> _output;
    private readonly YamlWriterOptions _options;
    private readonly bool _ownsOutput;
    private readonly int _indentSize;

    private WriterFrame[] _frames = new WriterFrame[8];
    private int _depth;
    private LineState _line;
    private bool _streamStarted;
    private bool _documentStarted;
    private bool _needsDocumentMarker;
    private bool _nodeStarted;
    private bool _commentOpen;
    private long _bytesWritten;
    private bool _isDisposed;

    /// <summary>
    /// Gets the number of bytes written so far.
    /// </summary>
    public long BytesWritten => _bytesWritten;

    /// <summary>
    /// Gets the current depth of nesting.
    /// </summary>
    public int CurrentDepth => _depth;

    /// <summary>
    /// Gets the options used by this writer.
    /// </summary>
    public YamlWriterOptions Options => _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="Utf8YamlWriter"/> class.
    /// </summary>
    /// <param name="output">The buffer writer to write to.</param>
    /// <param name="options">The writer options.</param>
    public Utf8YamlWriter(IBufferWriter<byte> output, YamlWriterOptions? options = null)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _options = options ?? YamlWriterOptions.Default;
        _indentSize = Math.Max(1, _options.IndentSize);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Utf8YamlWriter"/> class that writes to a stream.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="options">The writer options.</param>
    public Utf8YamlWriter(Stream stream, YamlWriterOptions? options = null)
        : this(new StreamBufferWriter(stream), options)
    {
        _ownsOutput = true;
    }

    /// <summary>
    /// Writes the YAML stream start. This is implicitly called on first write.
    /// </summary>
    public void WriteStreamStart()
    {
        if (_streamStarted)
        {
            return;
        }

        _streamStarted = true;

        if (_options.EmitYamlDirective)
        {
            WriteRaw("%YAML 1.2"u8);
            WriteNewLine();
            _needsDocumentMarker = true;
        }
    }

    /// <summary>
    /// Writes the YAML stream end.
    /// </summary>
    public void WriteStreamEnd() => Flush();

    /// <summary>
    /// Writes a document start marker (---).
    /// </summary>
    /// <remarks>
    /// The marker is omitted for the first document unless <see cref="YamlWriterOptions.EmitDocumentMarkers"/>
    /// or <see cref="YamlWriterOptions.EmitYamlDirective"/> is set.
    /// </remarks>
    public void WriteDocumentStart() => WriteDocumentStart(version: null, tagDirectives: [], isExplicit: false);

    internal void WriteDocumentStart(string? version, IList<TagDirective> tagDirectives, bool isExplicit)
    {
        EnsureStreamStarted();

        if (version is not null)
        {
            WriteDirective("%YAML "u8, version);
        }

        foreach (var (handle, prefix) in tagDirectives)
        {
            WriteDirective("%TAG "u8, $"{handle} {prefix}");
        }

        if (isExplicit || _options.EmitDocumentMarkers || _needsDocumentMarker || _documentStarted)
        {
            if (_line != LineState.Start)
            {
                WriteNewLine();
            }

            WriteRaw("---"u8);
            _line = LineState.NeedsSpace;
        }

        _documentStarted = true;
        _needsDocumentMarker = false;
    }

    /// <summary>
    /// Writes a document end marker (...).
    /// </summary>
    /// <remarks>
    /// The marker is only written if <see cref="YamlWriterOptions.EmitDocumentMarkers"/> is set.
    /// </remarks>
    public void WriteDocumentEnd() => WriteDocumentEnd(isExplicit: false);

    internal void WriteDocumentEnd(bool isExplicit)
    {
        if (_line != LineState.Start)
        {
            WriteNewLine();
        }

        if (isExplicit || _options.EmitDocumentMarkers)
        {
            WriteRaw("..."u8);
            WriteNewLine();
        }

        _documentStarted = false;
        _needsDocumentMarker = true;
    }

    /// <summary>
    /// Writes the start of a mapping (block style by default).
    /// </summary>
    /// <param name="style">The collection style to use.</param>
    public void WriteMappingStart(CollectionStyle style = CollectionStyle.Block)
        => StartCollection(isMapping: true, style);

    /// <summary>
    /// Writes the end of a mapping.
    /// </summary>
    /// <exception cref="InvalidOperationException">The innermost open collection is not a mapping.</exception>
    public void WriteMappingEnd() => EndCollection(isMapping: true);

    /// <summary>
    /// Writes the start of a sequence (block style by default).
    /// </summary>
    /// <param name="style">The collection style to use.</param>
    public void WriteSequenceStart(CollectionStyle style = CollectionStyle.Block)
        => StartCollection(isMapping: false, style);

    /// <summary>
    /// Writes the end of a sequence.
    /// </summary>
    /// <exception cref="InvalidOperationException">The innermost open collection is not a sequence.</exception>
    public void WriteSequenceEnd() => EndCollection(isMapping: false);

    /// <summary>
    /// Writes a mapping key property name.
    /// </summary>
    /// <param name="propertyName">The property name.</param>
    public void WritePropertyName(string propertyName) => WritePropertyName(propertyName.AsSpan(), ScalarStyle.Any);

    /// <summary>
    /// Writes a mapping key property name.
    /// </summary>
    /// <param name="propertyName">The property name.</param>
    public void WritePropertyName(ReadOnlySpan<char> propertyName) => WritePropertyName(propertyName, ScalarStyle.Any);

    /// <summary>
    /// Writes a mapping key property name in the given style.
    /// </summary>
    /// <param name="propertyName">The property name.</param>
    /// <param name="style">
    /// The style to use. Block styles are treated as <see cref="ScalarStyle.Any"/>, and a quoted style is used
    /// instead if the name cannot be represented in the given style.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// The innermost open collection is not a mapping, or an anchor or tag was written before the name.
    /// </exception>
    public void WritePropertyName(ReadOnlySpan<char> propertyName, ScalarStyle style)
    {
        if (_depth == 0 || !_frames[_depth - 1].IsMapping)
        {
            throw new InvalidOperationException("A property name can only be written inside a mapping.");
        }

        if (_nodeStarted)
        {
            throw new InvalidOperationException(
                $"An anchor or tag cannot be applied to a property name. Use {nameof(WriteString)} to write the key.");
        }

        var resolved = ResolveInlineStyle(propertyName, style);
        var maxLength = resolved == ScalarStyle.DoubleQuoted
            ? MaxImplicitKeyLength / MaxEscapeLength
            : MaxImplicitKeyLength / 2;

        if (propertyName.Length > maxLength)
        {
            BeginNode();
            WriteInlineScalar(propertyName, resolved);
            _line = LineState.Complete;
            return;
        }

        ref var frame = ref _frames[_depth - 1];
        WriteEntrySeparator(ref frame);
        frame.ExpectsValue = true;
        frame.HasExplicitKey = false;

        WriteInlineScalar(propertyName, resolved);
        WriteRaw((byte)':');
        _line = LineState.NeedsSpace;
    }

    /// <summary>
    /// Writes an anchor definition for the next node.
    /// </summary>
    /// <param name="anchorName">The anchor name.</param>
    public void WriteAnchor(string anchorName)
    {
        ArgumentException.ThrowIfNullOrEmpty(anchorName);
        WriteProperty((byte)'&', anchorName);
    }

    /// <summary>
    /// Writes an alias reference.
    /// </summary>
    /// <param name="anchorName">The anchor name to reference.</param>
    public void WriteAlias(string anchorName)
    {
        ArgumentException.ThrowIfNullOrEmpty(anchorName);
        WriteProperty((byte)'*', anchorName);
        _nodeStarted = false;

        // An alias name can contain ':', so a following "key: " or "," indicator must not touch it.
        _line = LineState.Complete;
    }

    /// <summary>
    /// Writes a tag for the next node.
    /// </summary>
    /// <param name="tag">
    /// The tag to write: a resolved tag such as <c>tag:yaml.org,2002:str</c>, a shorthand such as <c>!!str</c>
    /// or <c>!local</c>, or the name of a local tag without the leading exclamation mark.
    /// </param>
    public void WriteTag(string tag)
    {
        ArgumentException.ThrowIfNullOrEmpty(tag);
        BeginNode();
        WriteInlineSeparator();
        WriteTagText(tag);
        _line = LineState.NeedsSpace;
        _nodeStarted = true;
    }

    /// <summary>
    /// Writes a comment. A text with several lines is written as several comments.
    /// </summary>
    /// <param name="comment">The comment text.</param>
    public void WriteComment(string comment)
    {
        ArgumentNullException.ThrowIfNull(comment);
        EnsureStreamStarted();

        foreach (var line in comment.AsSpan().EnumerateLines())
        {
            var ownLine = _line == LineState.Start;

            if (ownLine)
            {
                WriteIndent(_depth == 0 ? 0 : _frames[_depth - 1].Indent);
            }
            else if (!CloseComment())
            {
                WriteRaw((byte)' ');
            }

            WriteRaw("# "u8);
            WriteText(line);

            if (ownLine)
            {
                WriteNewLine();
                continue;
            }

            // The node that follows continues on the next line.
            _commentOpen = true;
            _line = LineState.Complete;
        }
    }

    /// <summary>
    /// Flushes any buffered data to the underlying output.
    /// </summary>
    public void Flush()
    {
        if (_output is StreamBufferWriter streamWriter)
        {
            streamWriter.Flush();
        }
    }

    /// <summary>
    /// Resets the writer to be reused with new output.
    /// </summary>
    public void Reset()
    {
        _depth = 0;
        _line = LineState.Start;
        _streamStarted = false;
        _documentStarted = false;
        _needsDocumentMarker = false;
        _nodeStarted = false;
        _commentOpen = false;
        _bytesWritten = 0;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        Flush();

        if (_ownsOutput && _output is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _isDisposed = true;
    }

    private void WriteDirective(ReadOnlySpan<byte> name, string value)
    {
        WriteRaw(name);
        WriteText(value);
        WriteNewLine();
        _needsDocumentMarker = true;
    }

    private void WriteProperty(byte indicator, string name)
    {
        BeginNode();
        WriteInlineSeparator();
        WriteRaw(indicator);
        WriteText(name);
        _line = LineState.NeedsSpace;
        _nodeStarted = true;
    }
}
