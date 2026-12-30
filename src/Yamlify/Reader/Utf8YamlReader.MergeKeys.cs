using System.Collections.Immutable;
using Yamlify.Schema;

namespace Yamlify;

/// <content>
/// Resolves merge keys. The value of a merge key is stepped over first. At the end of its mapping, the reader goes
/// back to it and reports the entries as if they were part of the mapping. The entries of the mapping itself therefore
/// always come first, and the first entry with a key is the one that counts.
/// </content>
public ref partial struct Utf8YamlReader
{
    /// <summary>A place inside of an open mapping to which the reader can return.</summary>
    private sealed record MergePosition(
        int Consumed,
        int Line,
        int LineStart,
        Frame Top,
        ImmutableDictionary<string, AnchoredNode>? Anchors,
        Mark TokenStart);

    /// <summary>
    /// An open mapping that has merge keys.
    /// </summary>
    private sealed record MergeScope
    {
        /// <summary>Gets the depth of the entries of the mapping.</summary>
        public required int Depth { get; init; }

        /// <summary>
        /// Gets the positions of the values that are still to be merged. If a mapping has several merge keys, the last
        /// one takes precedence, as for other repeated keys.
        /// </summary>
        public required ImmutableStack<MergePosition> Values { get; init; }

        /// <summary>Gets the end of the mapping, once the reader got there and started to merge.</summary>
        public MergePosition? End { get; init; }

        /// <summary>Gets the depth of the entries of the mapping that is being merged, or 0 outside of one.</summary>
        public int MergedDepth { get; init; }

        public required MergeScope? Outer { get; init; }
    }

    /// <summary>
    /// Gets whether the current token is a plain <c>&lt;&lt;</c>. With quotes or tagged as a string it is an ordinary key.
    /// </summary>
    internal readonly bool IsMergeKey =>
        _scalarStyle == ScalarStyle.Plain
        && _valueSpan.SequenceEqual("<<"u8)
        && _nodeTag is null or YamlTags.Merge;

    /// <summary>
    /// Gets whether the current key belongs to a mapping that is merged into the one being read.
    /// </summary>
    internal readonly bool IsInMergedMapping
    {
        get
        {
            if (_mergeScope is not { } scope)
            {
                return false;
            }

            // A merged mapping with merge keys has a scope of its own, which is not merging yet.
            return scope.MergedDepth == _currentDepth
                || (scope.End is null && scope.Outer?.MergedDepth == _currentDepth);
        }
    }

    /// <summary>
    /// Steps over the current merge key and its value, which is read at the end of the mapping.
    /// </summary>
    internal void DeferMerge()
    {
        var value = SaveMergePosition();
        _mergeScope = _mergeScope is { End: null } scope && scope.Depth == _currentDepth
            ? scope with { Values = scope.Values.Push(value) }
            : new MergeScope { Depth = _currentDepth, Values = [value], Outer = _mergeScope };

        StepOverNode();
        Read();
    }

    /// <summary>
    /// Moves to the last token of the next node. Aliases are not followed, but the anchors in the node are kept,
    /// because the rest of the document can refer to them.
    /// </summary>
    private void StepOverNode()
    {
        var depth = _currentDepth;
        _nodeTag = null;
        while (ReadToken())
        {
            if (_tokenType == YamlTokenType.Tag)
            {
                _nodeTag = _resolvedTag;
            }
            else if (_tokenType == YamlTokenType.Anchor)
            {
                SaveAnchor();
            }
            else if (_currentDepth == depth)
            {
                return;
            }
            else
            {
                _nodeTag = null;
            }
        }
    }

    /// <summary>
    /// Handles the start and the end of mappings that are being merged.
    /// </summary>
    /// <returns>Whether the current token is to be reported. Otherwise, the next one has to be read.</returns>
    private bool ContinueMerge()
    {
        while (_mergeScope is { } scope)
        {
            if (scope.End is null)
            {
                if (_tokenType != YamlTokenType.MappingEnd || _currentDepth != scope.Depth - 1)
                {
                    return true;
                }

                // Opens the mapping again, so that it encloses the merged entries.
                scope = scope with { End = SaveMergePosition() };
                Push(default, default);
                _currentDepth++;
                MoveToNextMerge(scope);
                return false;
            }

            if (scope.MergedDepth != 0)
            {
                if (_tokenType != YamlTokenType.MappingEnd || _currentDepth != scope.MergedDepth - 1)
                {
                    return true;
                }

                scope = scope with { MergedDepth = 0 };
            }
            else if (_tokenType == YamlTokenType.MappingStart)
            {
                _mergeScope = scope with { MergedDepth = _currentDepth };
                return false;
            }
            else if (_tokenType == YamlTokenType.SequenceStart && _currentDepth == scope.Depth + 1)
            {
                return false;
            }
            else if (_tokenType != YamlTokenType.SequenceEnd)
            {
                throw new YamlException(
                    "The value of the merge key '<<' has to be a mapping or a sequence of mappings.",
                    _tokenStart);
            }

            _mergeScope = scope;
            if (_aliasReturn is not null)
            {
                ReturnFromAlias();
            }

            if (_currentDepth > scope.Depth)
            {
                return false;
            }

            if (!scope.Values.IsEmpty)
            {
                MoveToNextMerge(scope);
                return false;
            }

            // The outer scope has to see this token as well, since it can be the end of a merged mapping there.
            Pop();
            _currentDepth--;
            _tokenType = YamlTokenType.MappingEnd;
            MoveTo(scope.End);
            _mergeScope = scope.Outer;
        }

        return true;
    }

    private void MoveToNextMerge(MergeScope scope)
    {
        _mergeScope = scope with { Values = scope.Values.Pop(out var value) };
        MoveTo(value);
    }

    private readonly MergePosition SaveMergePosition() =>
        new(_consumed, _line, _lineStart, _top, _anchors, _tokenStart);

    private void MoveTo(MergePosition position)
    {
        _consumed = position.Consumed;
        _line = position.Line;
        _lineStart = position.LineStart;
        _top = position.Top;
        _anchors = position.Anchors;
        _tokenStart = position.TokenStart;
    }
}
