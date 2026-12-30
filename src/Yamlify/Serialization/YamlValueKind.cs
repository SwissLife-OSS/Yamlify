namespace Yamlify.Serialization;

/// <summary>
/// Specifies the kind of a <see cref="YamlValue"/>.
/// </summary>
public enum YamlValueKind
{
    /// <summary>The null value.</summary>
    Null,

    /// <summary>A boolean.</summary>
    Boolean,

    /// <summary>A 64-bit signed integer.</summary>
    Integer,

    /// <summary>A double-precision floating-point number.</summary>
    Float,

    /// <summary>A string.</summary>
    String,

    /// <summary>A list of values.</summary>
    Sequence,

    /// <summary>A list of named values.</summary>
    Mapping
}
