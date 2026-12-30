using Yamlify.Schema;

namespace Yamlify.Nodes;

/// <summary>
/// Emitter for writing YamlDocument instances to YAML output.
/// </summary>
internal sealed class YamlDocumentEmitter
{
    private readonly Utf8YamlWriter _writer;

    // The nodes that are written with an anchor: those that have a name, and those that are used repeatedly.
    private readonly Dictionary<YamlNode, string> _anchors = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<string> _anchorNames = [];
    private readonly HashSet<YamlNode> _visitedNodes = new(ReferenceEqualityComparer.Instance);
    private int _anchorCounter;

    public YamlDocumentEmitter(Utf8YamlWriter writer)
    {
        _writer = writer;
    }

    /// <summary>
    /// Writes a document.
    /// </summary>
    /// <param name="document">The document to write.</param>
    /// <param name="next">The document that follows, or <c>null</c>.</param>
    public void Emit(YamlDocument document, YamlDocument? next)
    {
        _anchors.Clear();
        _anchorNames.Clear();
        _anchorCounter = 0;

        _writer.WriteDocumentStart(document.Version, document.TagDirectives, document.HasExplicitStart);

        if (document.RootNode is { } root)
        {
            _visitedNodes.Clear();
            ReserveAnchorNames(root);

            _visitedNodes.Clear();
            AssignAnchors(root);

            _visitedNodes.Clear();
            EmitNode(root);
        }
        else
        {
            _writer.WriteNull();
        }

        // Directives are only recognized at the start of the stream or behind a document end marker.
        var nextHasDirectives = next is not null && (next.Version is not null || next.TagDirectives.Count > 0);
        _writer.WriteDocumentEnd(document.HasExplicitEnd || nextHasDirectives);
    }

    private void ReserveAnchorNames(YamlNode node)
    {
        if (!_visitedNodes.Add(node))
        {
            return;
        }

        // If several nodes have the same name, only the first one keeps it.
        if (node is not YamlAliasNode && node.Anchor is { } name && _anchorNames.Add(name))
        {
            _anchors.Add(node, name);
        }

        switch (node)
        {
            case YamlSequenceNode sequence:
                foreach (var item in sequence)
                {
                    ReserveAnchorNames(item);
                }

                break;

            case YamlMappingNode mapping:
                foreach (var (key, value) in mapping)
                {
                    ReserveAnchorNames(key);
                    ReserveAnchorNames(value);
                }

                break;
        }
    }

    private void AssignAnchors(YamlNode node)
    {
        if (!_visitedNodes.Add(node))
        {
            // Scalars without a name are repeated instead, for example the shared null node.
            if (node is not (YamlAliasNode or YamlScalarNode { Anchor: null }) && !_anchors.ContainsKey(node))
            {
                _anchors.Add(node, CreateAnchorName());
            }

            return;
        }

        switch (node)
        {
            case YamlSequenceNode sequence:
                foreach (var item in sequence)
                {
                    AssignAnchors(item);
                }

                break;

            case YamlMappingNode mapping:
                foreach (var (key, value) in mapping)
                {
                    AssignAnchors(key);
                    AssignAnchors(value);
                }

                break;
        }
    }

    private string CreateAnchorName()
    {
        string name;
        do
        {
            name = $"anchor{++_anchorCounter}";
        }
        while (!_anchorNames.Add(name));

        return name;
    }

    private void EmitNode(YamlNode node)
    {
        if (node is YamlAliasNode alias)
        {
            _writer.WriteAlias(alias.AnchorName);
            return;
        }

        if (_anchors.TryGetValue(node, out var anchor))
        {
            if (!_visitedNodes.Add(node))
            {
                _writer.WriteAlias(anchor);
                return;
            }

            _writer.WriteAnchor(anchor);
        }

        if (HasSignificantTag(node))
        {
            _writer.WriteTag(node.Tag!);
        }

        switch (node)
        {
            case YamlScalarNode { IsNull: true }:
                _writer.WriteNull();
                break;

            case YamlScalarNode scalar:
                _writer.WriteString(scalar.Value, _writer.GetPreservingStyle(scalar.Value, scalar.Style));
                break;

            case YamlSequenceNode sequence:
                _writer.WriteSequenceStart(sequence.Style);
                foreach (var item in sequence)
                {
                    EmitNode(item);
                }

                _writer.WriteSequenceEnd();
                break;

            case YamlMappingNode mapping:
                _writer.WriteMappingStart(mapping.Style);
                foreach (var (key, value) in mapping)
                {
                    EmitKey(key);
                    EmitNode(value);
                }

                _writer.WriteMappingEnd();
                break;
        }
    }

    private void EmitKey(YamlNode key)
    {
        // For every other key, the writer adds the "? " indicator.
        if (key is YamlScalarNode scalar && !_anchors.ContainsKey(key) && !HasSignificantTag(key))
        {
            if (scalar.IsNull)
            {
                _writer.WritePropertyName("null", ScalarStyle.Verbatim);
            }
            else
            {
                _writer.WritePropertyName(scalar.Value, _writer.GetPreservingStyle(scalar.Value, scalar.Style));
            }

            return;
        }

        EmitNode(key);
    }

    /// <summary>
    /// Returns whether the node has a tag that a reader would not infer from the value.
    /// </summary>
    private static bool HasSignificantTag(YamlNode node)
        => !string.IsNullOrEmpty(node.Tag)
            && !(node is YamlScalarNode { Style: ScalarStyle.Plain } scalar
                && CoreSchema.Instance.ResolveScalarTag(scalar.Value) == node.Tag);
}
