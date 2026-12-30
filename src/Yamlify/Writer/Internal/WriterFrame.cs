namespace Yamlify;

/// <summary>
/// Describes one open collection of a <see cref="Utf8YamlWriter"/>.
/// </summary>
internal struct WriterFrame
{
    public bool IsMapping;
    public bool IsFlow;

    /// <summary>The column at which the entries of a block collection start.</summary>
    public int Indent;

    /// <summary>The collection has at least one entry.</summary>
    public bool HasEntries;

    /// <summary>A mapping key was written and its value has not been started yet.</summary>
    public bool ExpectsValue;

    /// <summary>The current mapping key was introduced by the "? " indicator.</summary>
    public bool HasExplicitKey;
}
