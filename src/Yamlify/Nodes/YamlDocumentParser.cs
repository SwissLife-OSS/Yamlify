using System.Text;

namespace Yamlify.Nodes;

/// <summary>
/// Parser for building YamlDocument instances from YAML input.
/// </summary>
internal sealed class YamlDocumentParser
{
    private const string MergeKey = "<<";

    private readonly Dictionary<string, YamlNode> _anchors = new();

    public List<YamlDocument> ParseDocuments(ReadOnlySpan<byte> utf8Yaml)
    {
        var reader = new Utf8YamlReader(utf8Yaml);
        var documents = new List<YamlDocument>();
        var document = new YamlDocument();

        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case YamlTokenType.VersionDirective:
                    document.Version = Encoding.UTF8.GetString(reader.ValueSpan);
                    break;

                case YamlTokenType.TagDirective:
                    document.TagDirectives.Add(ParseTagDirective(reader.ValueSpan));
                    break;

                case YamlTokenType.DocumentStart:
                    ParseDocument(ref reader, document);
                    documents.Add(document);
                    document = new YamlDocument();
                    break;
            }
        }

        return documents;
    }

    private static TagDirective ParseTagDirective(ReadOnlySpan<byte> value)
    {
        var handleLength = value.IndexOfAny(" \t"u8);
        return new TagDirective(
            Encoding.UTF8.GetString(value[..handleLength]),
            Encoding.UTF8.GetString(value[handleLength..].TrimStart(" \t"u8)));
    }

    private void ParseDocument(ref Utf8YamlReader reader, YamlDocument document)
    {
        _anchors.Clear();

        // The value of a document token is its marker, which is empty if the document has none.
        document.HasExplicitStart = !reader.ValueSpan.IsEmpty;
        reader.Read();
        document.RootNode = ParseNode(ref reader);
        document.HasExplicitEnd = !reader.ValueSpan.IsEmpty;
    }

    private YamlNode ParseNode(ref Utf8YamlReader reader)
    {
        string? anchor = null;
        string? tag = null;

        while (reader.TokenType is YamlTokenType.Anchor or YamlTokenType.Tag)
        {
            if (reader.TokenType == YamlTokenType.Anchor)
            {
                anchor = reader.GetString();
            }
            else
            {
                tag = reader.GetString();
            }

            reader.Read();
        }

        if (reader.TokenType == YamlTokenType.Alias)
        {
            return ParseAlias(ref reader);
        }

        if (anchor is not null)
        {
            // An alias inside of this node must not refer to an earlier node with the same anchor.
            _anchors.Remove(anchor);
        }

        YamlNode node = reader.TokenType switch
        {
            YamlTokenType.MappingStart => ParseMapping(ref reader),
            YamlTokenType.SequenceStart => ParseSequence(ref reader),
            _ => ParseScalar(ref reader)
        };

        node.Anchor = anchor;
        node.Tag = tag;

        if (anchor is not null)
        {
            // A node inside of this one that uses the same anchor starts later and therefore takes precedence.
            _anchors.TryAdd(anchor, node);
        }

        return node;
    }

    private static YamlScalarNode ParseScalar(ref Utf8YamlReader reader)
    {
        var node = new YamlScalarNode(reader.GetString())
        {
            Style = reader.ScalarStyle,
            Start = reader.TokenStart,
            End = reader.Position
        };

        reader.Read();
        return node;
    }

    private YamlMappingNode ParseMapping(ref Utf8YamlReader reader)
    {
        var node = new YamlMappingNode
        {
            Style = reader.CollectionStyle,
            Start = reader.TokenStart
        };
        var indexes = new Dictionary<string, int>();

        reader.Read();

        while (reader.TokenType != YamlTokenType.MappingEnd)
        {
            var key = ParseNode(ref reader);
            var value = ParseNode(ref reader);

            // The last value of a duplicate key wins. Merge keys are kept, because each one adds other entries.
            if (key is YamlScalarNode { Value: { } name }
                && name != MergeKey
                && !indexes.TryAdd(name, node.Count))
            {
                node.SetValueAt(indexes[name], value);
                continue;
            }

            node.Add(key, value);
        }

        node.End = reader.Position;
        reader.Read();

        return node;
    }

    private YamlSequenceNode ParseSequence(ref Utf8YamlReader reader)
    {
        var node = new YamlSequenceNode
        {
            Style = reader.CollectionStyle,
            Start = reader.TokenStart
        };

        reader.Read();

        while (reader.TokenType != YamlTokenType.SequenceEnd)
        {
            node.Add(ParseNode(ref reader));
        }

        node.End = reader.Position;
        reader.Read();

        return node;
    }

    private YamlNode ParseAlias(ref Utf8YamlReader reader)
    {
        var name = reader.GetString()!;

        // The node is shared rather than copied, because copies of nested aliases grow exponentially.
        // An alias to a node that is still open stays an alias, so a loaded document never contains a cycle.
        if (!_anchors.TryGetValue(name, out var node))
        {
            node = new YamlAliasNode(name)
            {
                Start = reader.TokenStart,
                End = reader.Position
            };
        }

        reader.Read();
        return node;
    }
}
