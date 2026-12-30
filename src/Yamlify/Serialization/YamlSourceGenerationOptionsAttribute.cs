namespace Yamlify.Serialization;

/// <summary>
/// Configures source generation options for a <see cref="YamlSerializerContext"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class YamlSourceGenerationOptionsAttribute : Attribute
{
    /// <summary>
    /// Gets or sets the property naming policy.
    /// </summary>
    public YamlKnownNamingPolicy PropertyNamingPolicy { get; set; } = YamlKnownNamingPolicy.KebabCase;

    /// <summary>
    /// Gets or sets the source generation mode.
    /// </summary>
    /// <remarks>
    /// This has no effect. Metadata and serialization logic are always generated.
    /// </remarks>
    public YamlSourceGenerationMode GenerationMode { get; set; } = YamlSourceGenerationMode.Default;

    /// <summary>
    /// Gets or sets the property ordering strategy.
    /// </summary>
    /// <remarks>
    /// When set to <see cref="YamlPropertyOrdering.Alphabetical"/>, properties will be serialized
    /// in alphabetical order by their serialized name. Using <see cref="YamlPropertyOrderAttribute"/>
    /// on any property when this is set to Alphabetical will cause a compile-time error.
    /// </remarks>
    public YamlPropertyOrdering PropertyOrdering { get; set; } = YamlPropertyOrdering.DeclarationOrder;

    /// <summary>
    /// Gets or sets whether to ignore null values during serialization.
    /// </summary>
    public bool IgnoreNullValues { get; set; }

    /// <summary>
    /// Gets or sets whether to ignore objects that would serialize to an empty mapping.
    /// </summary>
    /// <remarks>
    /// When true, a property is omitted if all nullable properties of its object are null. Empty strings and
    /// collections count as null if they are ignored as well. Properties that cannot be null, such as an <see cref="int"/>, do not count as content.
    /// </remarks>
    public bool IgnoreEmptyObjects { get; set; }

    /// <summary>
    /// Gets or sets whether to ignore read-only properties.
    /// </summary>
    public bool IgnoreReadOnlyProperties { get; set; }

    /// <summary>
    /// Gets or sets whether to include fields.
    /// </summary>
    public bool IncludeFields { get; set; }

    /// <summary>
    /// Gets or sets whether to write indented YAML.
    /// </summary>
    public bool WriteIndented { get; set; } = true;

    /// <summary>
    /// Gets or sets the default indent size.
    /// </summary>
    public int IndentSize { get; set; } = 2;

    /// <summary>
    /// Gets or sets whether sequence items should be indented relative to their parent key.
    /// When true (default), sequence items are indented:
    /// <code>
    /// resources:
    ///   - name: foo
    /// </code>
    /// When false, sequence items are at the same level as the parent key (compact style):
    /// <code>
    /// resources:
    /// - name: foo
    /// </code>
    /// </summary>
    public bool IndentSequenceItems { get; set; } = true;

    /// <summary>
    /// Gets or sets the default scalar style.
    /// </summary>
    public ScalarStyle DefaultScalarStyle { get; set; } = ScalarStyle.Any;

    /// <summary>
    /// Gets or sets the position of type discriminator properties during serialization.
    /// </summary>
    /// <remarks>
    /// When set to <see cref="DiscriminatorPosition.PropertyOrder"/> (default), discriminator properties
    /// are written according to their <see cref="YamlPropertyOrderAttribute"/> or declaration order.
    /// When set to <see cref="DiscriminatorPosition.First"/>, discriminator properties are always
    /// written first, regardless of their order attribute.
    /// </remarks>
    public DiscriminatorPosition DiscriminatorPosition { get; set; } = DiscriminatorPosition.PropertyOrder;

    /// <summary>
    /// Gets or sets whether properties holding an empty collection are omitted.
    /// Use <see cref="KeepEmptyValueAttribute"/> to exclude individual properties.
    /// </summary>
    public bool IgnoreEmptyCollections { get; set; }

    /// <summary>
    /// Gets or sets whether properties holding an empty string are omitted.
    /// Use <see cref="KeepEmptyValueAttribute"/> to exclude individual properties.
    /// </summary>
    public bool IgnoreEmptyStrings { get; set; }

    /// <summary>
    /// Gets or sets whether <see cref="double"/> and <see cref="float"/> values without a fraction are written
    /// with a decimal point, as in <c>1.0</c>.
    /// </summary>
    public bool AlwaysWriteDecimalPoint { get; set; }

    /// <summary>
    /// Gets or sets whether merge keys (<c>&lt;&lt;</c>) are resolved when YAML is read.
    /// </summary>
    /// <remarks>
    /// Merge keys are not part of YAML 1.2. By default, they throw a <see cref="YamlException"/>. When true, the
    /// entries of the merged mappings are read into the type like those of the mapping itself, which take precedence.
    /// This is decided at compile time and only affects the types of this context. Merge keys are never written.
    /// </remarks>
    public bool AllowMergeKeys { get; set; }

    /// <summary>
    /// Gets or sets the line break, either "\n" or "\r\n".
    /// </summary>
    public string NewLine { get; set; } = "\n";
}
