namespace Yamlify.Serialization;

/// <summary>
/// Reports YAML that does not fit the type it is read into. Used by generated code and available to custom converters.
/// </summary>
public static class YamlReadErrors
{
    /// <summary>
    /// Creates an exception for a value of the wrong kind or with invalid content.
    /// </summary>
    /// <remarks>
    /// The message does not contain the value, because it could be a secret.
    /// </remarks>
    /// <param name="reader">The reader, positioned at the value.</param>
    /// <param name="expected">What was expected, with its article, for example <c>a mapping</c>.</param>
    /// <returns>The exception to throw.</returns>
    public static YamlException UnexpectedValue(in Utf8YamlReader reader, string expected)
    {
        var message = reader.TokenType switch
        {
            YamlTokenType.Scalar => $"The value is not {expected}.",
            YamlTokenType.MappingStart => $"Expected {expected}, but found a mapping.",
            YamlTokenType.SequenceStart => $"Expected {expected}, but found a sequence.",
            _ => $"Expected {expected}, but found the token {reader.TokenType}."
        };

        return new YamlException(message, reader.TokenStart);
    }

    /// <summary>
    /// Throws if the current mapping key is a merge key (<c>&lt;&lt;</c>). Merge keys are not part of YAML 1.2.
    /// Reading one like any other key would lose the entries that it stands for.
    /// </summary>
    /// <param name="reader">The reader, positioned at a mapping key.</param>
    /// <exception cref="YamlException">The key is a merge key.</exception>
    public static void ThrowIfMergeKey(in Utf8YamlReader reader)
    {
        if (reader.IsMergeKey)
        {
            throw new YamlException(
                "The merge key '<<' is not allowed. Set AllowMergeKeys in [YamlSourceGenerationOptions] to resolve it.",
                reader.TokenStart);
        }
    }
}
