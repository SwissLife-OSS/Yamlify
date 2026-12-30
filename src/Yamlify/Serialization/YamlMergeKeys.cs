namespace Yamlify.Serialization;

/// <summary>
/// Resolves merge keys (<c>&lt;&lt;</c>) while a mapping is read. Used by generated code if
/// <see cref="YamlSourceGenerationOptionsAttribute.AllowMergeKeys"/> is set, and available to custom converters.
/// </summary>
/// <remarks>
/// The entries of a merged mapping are reported after those of the mapping itself. The first entry with a key counts,
/// so a merged entry has to be skipped if its key was read before.
/// </remarks>
/// <example>
/// <code>
/// reader.Read();
/// while (reader.TokenType != YamlTokenType.MappingEnd)
/// {
///     if (YamlMergeKeys.TryDefer(ref reader))
///     {
///         continue;
///     }
///
///     var isMerged = YamlMergeKeys.IsMerged(in reader);
///     var key = reader.GetString()!;
///     reader.Read();
///     if (isMerged &amp;&amp; result.ContainsKey(key))
///     {
///         reader.Skip();
///         continue;
///     }
///
///     result[key] = ReadValue(ref reader);
/// }
///
/// reader.Read();
/// </code>
/// </example>
public static class YamlMergeKeys
{
    /// <summary>
    /// Moves past the current mapping key and its value if it is a merge key. The entries it stands for follow at the
    /// end of the mapping.
    /// </summary>
    /// <param name="reader">The reader, positioned at a mapping key.</param>
    /// <returns>True if the key was a merge key. The reader is then at the next key or at the end of the mapping.</returns>
    /// <exception cref="YamlException">The YAML is not valid.</exception>
    public static bool TryDefer(ref Utf8YamlReader reader)
    {
        if (!reader.IsMergeKey)
        {
            return false;
        }

        reader.DeferMerge();
        return true;
    }

    /// <summary>
    /// Gets whether the current mapping key comes from a merged mapping.
    /// </summary>
    /// <param name="reader">The reader, positioned at a mapping key.</param>
    /// <returns>True if the key comes from a merged mapping, false if it is in the mapping itself.</returns>
    public static bool IsMerged(in Utf8YamlReader reader) => reader.IsInMergedMapping;
}
