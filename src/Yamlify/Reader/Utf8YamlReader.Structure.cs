using System.Text;

namespace Yamlify;

public ref partial struct Utf8YamlReader
{
    private static ReadOnlySpan<byte> ByteOrderMark => [0xEF, 0xBB, 0xBF];

    private bool ReadStreamStart()
    {
        _tokenStart = Position;
        _stage = ReaderStage.BetweenDocuments;
        return Emit(YamlTokenType.StreamStart);
    }

    private bool ReadDocumentStart()
    {
        while (true)
        {
            SkipTrivia();

            if (Column == 0 && !_hasDirectives && _buffer[_consumed..].StartsWith(ByteOrderMark))
            {
                _consumed += ByteOrderMark.Length;
                _lineStart = _consumed;
                continue;
            }

            if (AtEnd)
            {
                if (_hasDirectives)
                {
                    throw Error("Directive without document - expected '---' after directive");
                }

                _stage = ReaderStage.Finished;
                return Emit(YamlTokenType.StreamEnd);
            }

            if (Column == 0 && _buffer[_consumed] == '%')
            {
                _hasDirectives = true;
                if (ReadDirective())
                {
                    return true;
                }

                continue;
            }

            if (!IsDocumentMarker("..."u8))
            {
                break;
            }

            if (_hasDirectives)
            {
                throw Error("Directive without document - expected '---' after directive");
            }

            _consumed += 3;
            ValidateEndOfLine();
        }

        var isExplicit = IsDocumentMarker("---"u8);
        if (isExplicit)
        {
            _valueSpan = _buffer.Slice(_consumed, 3);
            _consumed += 3;
        }
        else if (_hasDirectives)
        {
            throw Error("Expected '---' after directive");
        }

        // Block collections cannot start on the line of the document marker.
        _rootContext = isExplicit ? NodeContext.None : NodeContext.CompactCollection;
        _hasDirectives = false;
        _hasVersionDirective = false;
        _top = new Frame { Indent = -1, Kind = FrameKind.Document };
        _stage = ReaderStage.InDocument;
        return Emit(YamlTokenType.DocumentStart);
    }

    private bool ReadDocumentContent()
    {
        if (_top.Phase == FramePhase.Entry)
        {
            _top.Phase = FramePhase.AfterEntry;
            return ReadBlockNode(-1, _rootContext);
        }

        SkipTrivia();

        if (IsDocumentMarker("..."u8))
        {
            _valueSpan = _buffer.Slice(_consumed, 3);
            _consumed += 3;
            ValidateEndOfLine();
        }
        else if (!AtEnd && !IsDocumentMarker("---"u8))
        {
            throw Error("Unexpected content after the end of the document root");
        }

        _tagHandles = null;
        _anchors = null;
        _aliasExpansion = 0;
        _stage = ReaderStage.BetweenDocuments;
        return Emit(YamlTokenType.DocumentEnd);
    }

    /// <summary>
    /// Reads a directive.
    /// </summary>
    /// <returns><c>false</c> if the directive is unknown and has been skipped.</returns>
    private bool ReadDirective()
    {
        var nameStart = ++_consumed;
        SkipToBlank();
        var name = _buffer[nameStart.._consumed];
        SkipBlanks();

        var valueStart = _consumed;
        if (name.SequenceEqual("YAML"u8))
        {
            if (_hasVersionDirective)
            {
                throw Error("Duplicate YAML directive");
            }

            _hasVersionDirective = true;
            SkipToBlank();
            _valueSpan = _buffer[valueStart.._consumed];

            if (_valueSpan.IsEmpty || _valueSpan.ContainsAnyExcept("0123456789."u8))
            {
                throw Error("Invalid version in YAML directive");
            }

            ValidateEndOfLine();
            SkipToLineEnd();
            return Emit(YamlTokenType.VersionDirective);
        }

        if (name.SequenceEqual("TAG"u8))
        {
            SkipToBlank();
            var handle = _buffer[valueStart.._consumed];
            if (handle.IsEmpty || handle[0] != '!' || handle[^1] != '!')
            {
                throw Error("Invalid handle in TAG directive");
            }

            SkipBlanks();
            var prefixStart = _consumed;
            SkipToBlank();
            if (prefixStart == _consumed)
            {
                throw Error("Missing prefix in TAG directive");
            }

            _tagHandles = new TagHandle(
                Encoding.UTF8.GetString(handle),
                Encoding.UTF8.GetString(_buffer[prefixStart.._consumed]),
                _tagHandles);

            _valueSpan = _buffer[valueStart.._consumed];

            ValidateEndOfLine();
            SkipToLineEnd();
            return Emit(YamlTokenType.TagDirective);
        }

        SkipToLineEnd();
        return false;
    }

    private void SkipToBlank()
    {
        while (!IsBlankOrEnd(_consumed))
        {
            _consumed++;
        }
    }

    private bool ReadBlockSequence()
    {
        SkipTrivia();

        if (AtEnd || IsAnyDocumentMarker() || Column < _top.Indent)
        {
            return EndCollection();
        }

        ValidateBlockIndentation();

        if (Column > _top.Indent)
        {
            throw Error("Invalid indentation in block sequence");
        }

        if (!IsIndicator('-'))
        {
            // The sequence may share its indentation with the parent mapping.
            return EndCollection();
        }

        _consumed++;
        return ReadBlockNode(_top.Indent, NodeContext.CompactCollection);
    }

    private bool ReadBlockMapping()
    {
        if (_top.Phase == FramePhase.Value)
        {
            SkipBlanks();
            if (!IsIndicator(':'))
            {
                throw Error("Expected ':' after mapping key");
            }

            _consumed++;
            _top.Phase = FramePhase.Entry;
            return ReadBlockNode(_top.Indent, NodeContext.SequenceAtParentIndent);
        }

        SkipTrivia();

        if (_top.Phase == FramePhase.ExplicitValue)
        {
            _top.Phase = FramePhase.Entry;
            if (AtEnd || Column != _top.Indent || !IsIndicator(':'))
            {
                return EmitEmptyScalar();
            }

            ValidateBlockIndentation();
            _consumed++;
            return ReadBlockNode(_top.Indent, NodeContext.CompactCollection | NodeContext.SequenceAtParentIndent);
        }

        if (AtEnd || IsAnyDocumentMarker() || Column < _top.Indent)
        {
            return EndCollection();
        }

        ValidateBlockIndentation();

        if (Column > _top.Indent)
        {
            throw Error("Invalid indentation in block mapping");
        }

        if (IsIndicator('?'))
        {
            _consumed++;
            _top.Phase = FramePhase.ExplicitValue;
            return ReadBlockNode(_top.Indent, NodeContext.CompactCollection | NodeContext.SequenceAtParentIndent);
        }

        if (!IsImplicitKey(flow: false))
        {
            throw Error("Expected a mapping key followed by ':'");
        }

        _top.Phase = FramePhase.Value;
        return ReadBlockNode(_top.Indent, NodeContext.ImplicitKey);
    }

    private bool ReadFlowSequence()
    {
        SkipFlowTrivia();
        var current = _buffer[_consumed];

        if (_top.Phase == FramePhase.AfterEntry && current == ',')
        {
            _consumed++;
            _top.Phase = FramePhase.EntryAfterComma;
            SkipFlowTrivia();
            current = _buffer[_consumed];
        }

        if (current == ']')
        {
            return EndFlowCollection();
        }

        ValidateFlowEntry(current);
        _top.Phase = FramePhase.AfterEntry;

        return IsIndicator('?', flow: true) || IsImplicitKey(flow: true)
            ? StartCollection(FrameKind.FlowPair, _top.Indent)
            : ReadFlowNode(NodeContext.Flow);
    }

    private bool ReadFlowMapping()
    {
        SkipFlowTrivia();
        var current = _buffer[_consumed];

        if (_top.Phase == FramePhase.Value)
        {
            return ReadFlowValue();
        }

        if (_top.Phase == FramePhase.AfterEntry && current == ',')
        {
            _consumed++;
            _top.Phase = FramePhase.EntryAfterComma;
            SkipFlowTrivia();
            current = _buffer[_consumed];
        }

        if (current == '}')
        {
            return EndFlowCollection();
        }

        ValidateFlowEntry(current);
        return ReadFlowKey();
    }

    private bool ReadFlowPair()
    {
        switch (_top.Phase)
        {
            case FramePhase.Entry:
                SkipFlowTrivia();
                return ReadFlowKey();

            case FramePhase.Value:
                SkipFlowTrivia();
                return ReadFlowValue();

            default:
                return EndCollection();
        }
    }

    private bool ReadFlowKey()
    {
        if (IsIndicator('?', flow: true))
        {
            _consumed++;
        }

        _top.Phase = FramePhase.Value;
        return ReadFlowNode(NodeContext.Flow);
    }

    private bool ReadFlowValue()
    {
        _top.Phase = FramePhase.AfterEntry;
        if (_buffer[_consumed] != ':')
        {
            return EmitEmptyScalar();
        }

        _consumed++;
        return ReadFlowNode(NodeContext.Flow);
    }

    private readonly void ValidateFlowEntry(byte current)
    {
        if (_top.Phase == FramePhase.AfterEntry)
        {
            throw Error("Expected ',' or the end of the flow collection");
        }

        if (current == ',')
        {
            throw Error("Unexpected ',' in flow collection");
        }
    }

    private bool EndFlowCollection()
    {
        if (_top.Phase == FramePhase.EntryAfterComma && !_options.AllowTrailingCommas)
        {
            throw Error("Trailing commas are not allowed");
        }

        _consumed++;
        return EndCollection();
    }

    private bool ReadFlowNode(NodeContext context)
    {
        SkipFlowTrivia();

        return _buffer[_consumed] is (byte)',' or (byte)']' or (byte)'}' || IsIndicator(':', flow: true)
            ? EmitEmptyScalar()
            : ReadNodeContent(_top.Indent, context);
    }

    private bool ReadBlockNode(int parentIndent, NodeContext context)
    {
        var line = _line;
        SkipTrivia();

        if (AtEnd || IsAnyDocumentMarker())
        {
            return EmitEmptyScalar();
        }

        if (line != _line)
        {
            var indent = CountIndentation();
            var isSequenceAtParentIndent = indent == parentIndent
                && Column == indent
                && (context & NodeContext.SequenceAtParentIndent) != 0
                && IsIndicator('-');

            if (indent <= parentIndent && !isSequenceAtParentIndent)
            {
                return EmitEmptyScalar();
            }

            context |= NodeContext.CompactCollection;
        }

        if ((context & NodeContext.ImplicitKey) != 0)
        {
            return IsIndicator(':') ? EmitEmptyScalar() : ReadNodeContent(parentIndent, context);
        }

        if (IsIndicator('-'))
        {
            return StartBlockCollection(FrameKind.BlockSequence, context);
        }

        if (IsIndicator('?') || ((context & NodeContext.CompactCollection) != 0 && IsImplicitKey(flow: false)))
        {
            return StartBlockCollection(FrameKind.BlockMapping, context);
        }

        return ReadNodeContent(parentIndent, context);
    }

    private bool StartBlockCollection(FrameKind kind, NodeContext context)
    {
        if ((context & NodeContext.CompactCollection) == 0)
        {
            throw Error("A block collection is not allowed here");
        }

        ValidateBlockIndentation();
        return StartCollection(kind, Column);
    }

    private bool ReadNodeContent(int parentIndent, NodeContext context)
    {
        var isFlow = (context & NodeContext.Flow) != 0;
        var isKey = (context & NodeContext.ImplicitKey) != 0;

        switch (_buffer[_consumed])
        {
            case (byte)'&':
                if ((context & NodeContext.HasAnchor) != 0)
                {
                    throw Error("A node can only have one anchor");
                }

                ReadName(YamlTokenType.Anchor, isFlow);
                ExpectNodeAfterProperty(parentIndent, context | NodeContext.HasAnchor);
                return true;

            case (byte)'!':
                if ((context & NodeContext.HasTag) != 0)
                {
                    throw Error("A node can only have one tag");
                }

                ReadTag(isFlow);
                ExpectNodeAfterProperty(parentIndent, context | NodeContext.HasTag);
                return true;

            case (byte)'*':
                if ((context & NodeContext.HasProperties) != 0)
                {
                    throw Error("An alias cannot have an anchor or a tag");
                }

                ReadName(YamlTokenType.Alias, isFlow);
                break;

            case (byte)'"':
                ScanQuotedScalar(ScalarStyle.DoubleQuoted, parentIndent);
                break;

            case (byte)'\'':
                ScanQuotedScalar(ScalarStyle.SingleQuoted, parentIndent);
                break;

            case (byte)'[':
                _consumed++;
                return StartCollection(FrameKind.FlowSequence, parentIndent);

            case (byte)'{':
                _consumed++;
                return StartCollection(FrameKind.FlowMapping, parentIndent);

            case (byte)'|' when !isFlow && !isKey:
                return ScanBlockScalar(ScalarStyle.Literal, parentIndent);

            case (byte)'>' when !isFlow && !isKey:
                return ScanBlockScalar(ScalarStyle.Folded, parentIndent);

            default:
                if (!CanStartPlainScalar(_consumed, isFlow))
                {
                    throw Error($"Unexpected character '{(char)_buffer[_consumed]}'");
                }

                ScanPlainScalar(isFlow, isKey, parentIndent);
                break;
        }

        if (!isFlow && !isKey)
        {
            ValidateEndOfLine();
        }

        return true;
    }

    private void ExpectNodeAfterProperty(int parentIndent, NodeContext context)
    {
        _hasPendingNode = true;
        _pendingIndent = parentIndent;
        _pendingContext = context & ~NodeContext.CompactCollection;
    }

    private bool ReadPendingNode()
    {
        _hasPendingNode = false;
        return (_pendingContext & NodeContext.Flow) != 0
            ? ReadFlowNode(_pendingContext)
            : ReadBlockNode(_pendingIndent, _pendingContext);
    }

    private void ReadName(YamlTokenType tokenType, bool flow)
    {
        var start = _consumed + 1;
        _consumed = SkipProperty(_consumed);
        if (start == _consumed || !IsSeparator(_consumed, flow))
        {
            throw Error("Invalid anchor or alias name");
        }

        _valueSpan = _buffer[start.._consumed];
        Emit(tokenType);
    }

    private void ReadTag(bool flow)
    {
        var start = _consumed;
        _consumed = SkipProperty(_consumed);
        _valueSpan = _buffer[start.._consumed];

        if (!IsSeparator(_consumed, flow)
            || (_valueSpan.StartsWith("!<"u8) && (_valueSpan.Length < 4 || _valueSpan[^1] != '>')))
        {
            throw Error("Invalid tag");
        }

        _resolvedTag = ResolveTag(Encoding.UTF8.GetString(_valueSpan));
        Emit(YamlTokenType.Tag);
    }

    private readonly string ResolveTag(string tag)
    {
        if (tag.StartsWith("!<", StringComparison.Ordinal))
        {
            return tag[2..^1];
        }

        // The non-specific tag "!" is never expanded.
        if (tag == "!")
        {
            return tag;
        }

        var handleLength = tag.IndexOf('!', 1) + 1;
        if (handleLength == 0)
        {
            handleLength = 1;
        }

        if (handleLength == tag.Length)
        {
            throw Error($"The tag '{tag}' has no suffix");
        }

        var handle = tag[..handleLength];
        var suffix = Uri.UnescapeDataString(tag[handleLength..]);
        for (var entry = _tagHandles; entry is not null; entry = entry.Previous)
        {
            if (entry.Handle == handle)
            {
                return entry.Prefix + suffix;
            }
        }

        return handle switch
        {
            "!" => "!" + suffix,
            "!!" => Schema.YamlTags.Prefix + suffix,
            _ => throw Error($"Undefined tag handle '{handle}'")
        };
    }
}
