namespace Yamlify.Serialization;

/// <summary>
/// Sets the style in which a collection property is written.
/// </summary>
/// <remarks>
/// Collections nested in a flow collection are always written in flow style.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class YamlCollectionStyleAttribute : Attribute
{
    /// <summary>
    /// Gets the collection style.
    /// </summary>
    public CollectionStyle Style { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="YamlCollectionStyleAttribute"/> class.
    /// </summary>
    /// <param name="style">The collection style.</param>
    public YamlCollectionStyleAttribute(CollectionStyle style)
    {
        Style = style;
    }
}
