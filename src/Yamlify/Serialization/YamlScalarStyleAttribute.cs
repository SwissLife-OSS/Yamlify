namespace Yamlify.Serialization;

/// <summary>
/// Sets the style in which a string property, or the strings in a collection property, are written.
/// </summary>
/// <remarks>
/// A quoted style is used instead for values that cannot be represented in the requested style.
/// Mapping keys and values of other types are not affected.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class YamlScalarStyleAttribute : Attribute
{
    /// <summary>
    /// Gets the scalar style.
    /// </summary>
    public ScalarStyle Style { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="YamlScalarStyleAttribute"/> class.
    /// </summary>
    /// <param name="style">The scalar style.</param>
    public YamlScalarStyleAttribute(ScalarStyle style)
    {
        Style = style;
    }
}
