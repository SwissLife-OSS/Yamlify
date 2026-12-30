using System.Text;
using Yamlify;

namespace Yamlify.Tests.TestSuite;

/// <summary>
/// Converts Yamlify parse events to the yaml-test-suite event format.
/// </summary>
public static class EventEmitter
{
    /// <summary>
    /// Parses YAML and returns events in the yaml-test-suite format.
    /// </summary>
    public static string EmitEvents(string yaml)
    {
        var bytes = Encoding.UTF8.GetBytes(yaml);
        return EmitEvents(bytes);
    }

    /// <summary>
    /// Parses YAML and returns events in the yaml-test-suite format.
    /// </summary>
    public static string EmitEvents(ReadOnlySpan<byte> utf8Yaml)
    {
        var sb = new StringBuilder();
        var reader = new Utf8YamlReader(utf8Yaml);
        var depth = 0;
        string? anchor = null;
        string? tag = null;

        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case YamlTokenType.StreamStart:
                    AppendLine("+STR");
                    depth++;
                    break;

                case YamlTokenType.StreamEnd:
                    depth--;
                    AppendLine("-STR");
                    break;

                case YamlTokenType.DocumentStart:
                    AppendLine(IsMarker(utf8Yaml, reader.TokenStart, "---"u8) ? "+DOC ---" : "+DOC");
                    depth++;
                    break;

                case YamlTokenType.DocumentEnd:
                    depth--;
                    AppendLine(IsMarker(utf8Yaml, reader.TokenStart, "..."u8) ? "-DOC ..." : "-DOC");
                    break;

                case YamlTokenType.MappingStart:
                    AppendLine((reader.CollectionStyle == CollectionStyle.Flow ? "+MAP {}" : "+MAP") + TakeProperties());
                    depth++;
                    break;

                case YamlTokenType.MappingEnd:
                    depth--;
                    AppendLine("-MAP");
                    break;

                case YamlTokenType.SequenceStart:
                    AppendLine((reader.CollectionStyle == CollectionStyle.Flow ? "+SEQ []" : "+SEQ") + TakeProperties());
                    depth++;
                    break;

                case YamlTokenType.SequenceEnd:
                    depth--;
                    AppendLine("-SEQ");
                    break;

                case YamlTokenType.Scalar:
                    var indicator = reader.ScalarStyle switch
                    {
                        ScalarStyle.SingleQuoted => '\'',
                        ScalarStyle.DoubleQuoted => '"',
                        ScalarStyle.Literal => '|',
                        ScalarStyle.Folded => '>',
                        _ => ':'
                    };
                    AppendLine($"=VAL{TakeProperties()} {indicator}{EscapeValue(reader.GetString() ?? "")}");
                    break;

                case YamlTokenType.Alias:
                    AppendLine($"=ALI *{reader.GetString()}");
                    break;

                case YamlTokenType.Anchor:
                    anchor = reader.GetString();
                    break;

                case YamlTokenType.Tag:
                    tag = reader.GetString();
                    break;

                case YamlTokenType.VersionDirective:
                case YamlTokenType.TagDirective:
                    // The event format has no representation for directives, only for their effect on tags.
                    break;

                default:
                    AppendLine($"(unexpected {reader.TokenType})");
                    break;
            }
        }

        return sb.ToString();

        void AppendLine(string text)
        {
            sb.Append(' ', Math.Max(0, depth)).Append(text).Append('\n');
        }

        string TakeProperties()
        {
            var properties = (anchor is null ? "" : $" &{anchor}") + (tag is null ? "" : $" <{tag}>");
            anchor = null;
            tag = null;
            return properties;
        }
    }

    private static bool IsMarker(ReadOnlySpan<byte> yaml, Mark position, ReadOnlySpan<byte> marker)
    {
        var rest = yaml[(int)Math.Min(position.Offset, yaml.Length)..];
        return rest.StartsWith(marker) && (rest.Length == marker.Length || rest[marker.Length] <= ' ');
    }

    /// <summary>
    /// Escapes special characters in values for the event format.
    /// </summary>
    private static string EscapeValue(string value)
    {
        var sb = new StringBuilder();
        foreach (char c in value)
        {
            switch (c)
            {
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\b':
                    sb.Append("\\b");
                    break;
                case '\0':
                    sb.Append("\\0");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                case '\\':
                    sb.Append("\\\\");
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }
}

/// <summary>
/// Compares expected and actual event trees.
/// </summary>
public static class EventComparer
{
    /// <summary>
    /// Compares two event trees for equality.
    /// </summary>
    /// <param name="expected">The expected event tree.</param>
    /// <param name="actual">The actual event tree.</param>
    /// <returns>True if the trees match, false otherwise.</returns>
    public static bool Compare(string expected, string actual)
    {
        var expectedEvents = ParseEvents(expected);
        var actualEvents = ParseEvents(actual);

        if (expectedEvents.Count != actualEvents.Count)
            return false;

        for (int i = 0; i < expectedEvents.Count; i++)
        {
            if (!EventsEqual(expectedEvents[i], actualEvents[i]))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Gets detailed differences between two event trees.
    /// </summary>
    public static List<string> GetDifferences(string expected, string actual)
    {
        var differences = new List<string>();
        var expectedEvents = ParseEvents(expected);
        var actualEvents = ParseEvents(actual);

        var maxCount = Math.Max(expectedEvents.Count, actualEvents.Count);
        for (int i = 0; i < maxCount; i++)
        {
            var exp = i < expectedEvents.Count ? expectedEvents[i] : "(missing)";
            var act = i < actualEvents.Count ? actualEvents[i] : "(missing)";

            if (!EventsEqual(exp, act))
            {
                differences.Add($"Line {i + 1}: Expected '{exp}', got '{act}'");
            }
        }

        return differences;
    }

    private static List<string> ParseEvents(string eventTree)
    {
        return eventTree
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.TrimStart(' ').TrimEnd('\r'))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
    }

    private static bool EventsEqual(string expected, string actual)
    {
        return expected == actual;
    }
}
