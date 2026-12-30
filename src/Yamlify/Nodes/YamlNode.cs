using System.Globalization;

namespace Yamlify.Nodes;

/// <summary>
/// Base class for all YAML nodes in the representation model.
/// </summary>
/// <remarks>
/// The representation model provides a mutable DOM-like API for YAML documents.
/// </remarks>
public abstract class YamlNode
{
    /// <summary>
    /// Gets or sets the anchor name for this node.
    /// </summary>
    public string? Anchor { get; set; }

    /// <summary>
    /// Gets or sets the tag for this node.
    /// </summary>
    public string? Tag { get; set; }

    /// <summary>
    /// Gets the type of this node.
    /// </summary>
    public abstract YamlNodeType NodeType { get; }

    /// <summary>
    /// Gets the start position of this node in the source.
    /// </summary>
    public Mark Start { get; internal set; }

    /// <summary>
    /// Gets the end position of this node in the source.
    /// </summary>
    public Mark End { get; internal set; }

    /// <summary>
    /// Accepts a visitor for traversing the node tree.
    /// </summary>
    /// <param name="visitor">The visitor to accept.</param>
    public abstract void Accept(IYamlVisitor visitor);

    /// <summary>
    /// Creates a deep clone of this node.
    /// </summary>
    /// <returns>A deep clone of this node.</returns>
    /// <remarks>
    /// A node that occurs several times below this node is cloned once, so the clone has the same structure.
    /// </remarks>
    public abstract YamlNode DeepClone();

    /// <summary>
    /// Clones this node as part of a larger clone.
    /// </summary>
    /// <param name="clones">The clones created so far, by their original node.</param>
    internal virtual YamlNode DeepClone(Dictionary<YamlNode, YamlNode> clones)
    {
        if (!clones.TryGetValue(this, out var clone))
        {
            clone = DeepClone();
            clones.Add(this, clone);
        }

        return clone;
    }

    // YamlScalarNode compares by value, but clones are tracked by identity.
    internal static Dictionary<YamlNode, YamlNode> CreateCloneMap() => new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Implicit conversion from string to YamlScalarNode.
    /// </summary>
    public static implicit operator YamlNode(string value) => new YamlScalarNode(value);

    /// <summary>
    /// Implicit conversion from int to YamlScalarNode.
    /// </summary>
    public static implicit operator YamlNode(int value) => (long)value;

    /// <summary>
    /// Implicit conversion from long to YamlScalarNode.
    /// </summary>
    public static implicit operator YamlNode(long value)
        => YamlScalarNode.CreatePlain(value.ToString(CultureInfo.InvariantCulture));

    /// <summary>
    /// Implicit conversion from double to YamlScalarNode.
    /// </summary>
    public static implicit operator YamlNode(double value) => YamlScalarNode.CreatePlain(value switch
    {
        double.PositiveInfinity => ".inf",
        double.NegativeInfinity => "-.inf",
        double.NaN => ".nan",
        _ => value.ToString(CultureInfo.InvariantCulture)
    });

    /// <summary>
    /// Implicit conversion from bool to YamlScalarNode.
    /// </summary>
    public static implicit operator YamlNode(bool value) => YamlScalarNode.CreatePlain(value ? "true" : "false");
}
