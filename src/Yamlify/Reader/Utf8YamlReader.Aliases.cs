using System.Collections.Immutable;
using System.Text;

namespace Yamlify;

/// <content>
/// Resolves aliases by reading the anchored node again. The state consists of immutable objects, so that a copy of
/// the reader can scan ahead without affecting the original.
/// </content>
public ref partial struct Utf8YamlReader
{
    /// <summary>
    /// The number of bytes that aliases may repeat in total. Without a limit, a few nested aliases expand to an
    /// amount of content that exhausts the memory.
    /// </summary>
    internal const int MaxAliasExpansion = 10_000_000;

    // Counted for each repeated token in addition to its value, because empty values take up memory as well.
    private const int AliasTokenCost = 8;

    /// <summary>
    /// The state of the reader right after an anchor. The anchors are those before this one, to which the aliases
    /// inside of the node refer.
    /// </summary>
    private sealed record AnchoredNode(
        int Consumed,
        int Line,
        int LineStart,
        Frame Top,
        int PendingIndent,
        NodeContext PendingContext,
        string? Tag,
        ImmutableDictionary<string, AnchoredNode> Anchors);

    /// <summary>The state of the reader right after an alias whose node is being read.</summary>
    private sealed record AliasReturn(
        int Consumed,
        int Line,
        int LineStart,
        Frame Top,
        int Depth,
        ImmutableDictionary<string, AnchoredNode> Anchors,
        AliasReturn? Previous);

    /// <summary>
    /// Moves from an anchor, a tag or an alias to the content of the node.
    /// </summary>
    private bool MoveToContent()
    {
        while (true)
        {
            switch (_tokenType)
            {
                case YamlTokenType.Tag:
                    _nodeTag = _resolvedTag;
                    break;

                case YamlTokenType.Anchor:
                    SaveAnchor();
                    break;

                case YamlTokenType.Alias:
                    MoveToAnchoredNode();
                    break;

                default:
                    if (_aliasReturn is not null)
                    {
                        CountAliasExpansion();
                    }

                    if (_mergeScope is not null && !ContinueMerge())
                    {
                        _nodeTag = null;
                        break;
                    }

                    if (_aliasReturn is not null)
                    {
                        ReturnFromAlias();
                    }

                    return true;
            }

            if (!ReadToken())
            {
                return false;
            }
        }
    }

    private void SaveAnchor()
    {
        var anchors = _anchors ?? ImmutableDictionary<string, AnchoredNode>.Empty;
        _anchors = anchors.SetItem(
            Encoding.UTF8.GetString(_valueSpan),
            new AnchoredNode(_consumed, _line, _lineStart, _top, _pendingIndent, _pendingContext, _nodeTag, anchors));
    }

    private void MoveToAnchoredNode()
    {
        var name = Encoding.UTF8.GetString(_valueSpan);
        for (var alias = _aliasReturn; alias is not null; alias = alias.Previous)
        {
            if (alias.Consumed == _consumed)
            {
                throw new YamlException($"The alias '*{name}' refers to a node that contains it.", _tokenStart);
            }
        }

        if (_anchors is null || !_anchors.TryGetValue(name, out var node))
        {
            throw new YamlException($"The alias '*{name}' does not refer to an earlier node.", _tokenStart);
        }

        _aliasReturn = new AliasReturn(_consumed, _line, _lineStart, _top, _currentDepth, _anchors, _aliasReturn);

        _consumed = node.Consumed;
        _line = node.Line;
        _lineStart = node.LineStart;
        _top = node.Top;
        _anchors = node.Anchors;
        _nodeTag = node.Tag;
        ExpectNodeAfterProperty(node.PendingIndent, node.PendingContext);
    }

    private void CountAliasExpansion()
    {
        _aliasExpansion += AliasTokenCost + _valueSpan.Length;
        if (_aliasExpansion > MaxAliasExpansion)
        {
            throw new YamlException(
                $"The aliases in the document repeat more than {MaxAliasExpansion} bytes.",
                _tokenStart);
        }
    }

    /// <summary>
    /// Continues after the alias if the current token is the last one of its node.
    /// </summary>
    private void ReturnFromAlias()
    {
        var isEnd = _tokenType is YamlTokenType.Scalar or YamlTokenType.MappingEnd or YamlTokenType.SequenceEnd;
        if (!isEnd || _currentDepth != _aliasReturn!.Depth)
        {
            return;
        }

        _consumed = _aliasReturn.Consumed;
        _line = _aliasReturn.Line;
        _lineStart = _aliasReturn.LineStart;
        _top = _aliasReturn.Top;
        _anchors = _aliasReturn.Anchors;
        _aliasReturn = _aliasReturn.Previous;
    }
}
