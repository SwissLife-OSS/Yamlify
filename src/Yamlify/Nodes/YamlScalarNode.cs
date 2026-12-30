using Yamlify.Schema;

namespace Yamlify.Nodes;

/// <summary>
/// Represents a YAML scalar value (string, number, boolean, null).
/// </summary>
public sealed class YamlScalarNode : YamlNode
{
    /// <summary>
    /// Represents a null scalar value.
    /// </summary>
    public static readonly YamlScalarNode Null = new(null) { Tag = YamlTags.Null, Style = ScalarStyle.Plain };

    /// <summary>
    /// Represents a true boolean value.
    /// </summary>
    public static readonly YamlScalarNode True = new("true") { Tag = YamlTags.Bool, Style = ScalarStyle.Plain };

    /// <summary>
    /// Represents a false boolean value.
    /// </summary>
    public static readonly YamlScalarNode False = new("false") { Tag = YamlTags.Bool, Style = ScalarStyle.Plain };

    /// <summary>
    /// Gets or sets the scalar value.
    /// </summary>
    public string? Value { get; set; }

    /// <summary>
    /// Gets or sets the style of this scalar.
    /// </summary>
    /// <remarks>
    /// The value of a <see cref="ScalarStyle.Plain"/> scalar determines its type: <c>80</c> is a number and
    /// <c>null</c> is null. With every other style, including <see cref="ScalarStyle.Any"/>, the value is a
    /// string and is quoted when necessary.
    /// </remarks>
    public ScalarStyle Style { get; set; }

    /// <inheritdoc/>
    public override YamlNodeType NodeType => YamlNodeType.Scalar;

    /// <summary>
    /// Initializes a new instance of the <see cref="YamlScalarNode"/> class.
    /// </summary>
    public YamlScalarNode()
    {
        Value = null;
        Style = ScalarStyle.Any;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="YamlScalarNode"/> class with a string value.
    /// </summary>
    /// <param name="value">The string, or <c>null</c> for a null scalar.</param>
    public YamlScalarNode(string? value)
    {
        Value = value;
        Style = ScalarStyle.Any;
    }

    /// <inheritdoc/>
    public override void Accept(IYamlVisitor visitor) => visitor.Visit(this);

    /// <inheritdoc/>
    public override YamlNode DeepClone() => new YamlScalarNode(Value)
    {
        Anchor = Anchor,
        Tag = Tag,
        Style = Style,
        Start = Start,
        End = End
    };

    /// <summary>
    /// Gets the value as a boolean.
    /// </summary>
    public bool GetBoolean()
    {
        return Value?.ToLowerInvariant() switch
        {
            "true" or "yes" or "on" => true,
            "false" or "no" or "off" => false,
            _ => throw new InvalidOperationException($"Cannot convert '{Value}' to boolean")
        };
    }

    /// <summary>
    /// Gets the value as an integer.
    /// </summary>
    public int GetInt32()
        => CoreSchema.TryGetInt64(Value, out var result) && result is >= int.MinValue and <= int.MaxValue
            ? (int)result
            : throw new InvalidOperationException($"Cannot convert '{Value}' to Int32");

    /// <summary>
    /// Gets the value as a long integer.
    /// </summary>
    public long GetInt64()
        => CoreSchema.TryGetInt64(Value, out var result)
            ? result
            : throw new InvalidOperationException($"Cannot convert '{Value}' to Int64");

    /// <summary>
    /// Gets the value as a double.
    /// </summary>
    public double GetDouble()
        => CoreSchema.TryGetDouble(Value, out var result)
            ? result
            : throw new InvalidOperationException($"Cannot convert '{Value}' to Double");

    /// <summary>
    /// Returns whether this scalar represents null.
    /// </summary>
    /// <remarks>
    /// Only a plain scalar such as <c>null</c> or <c>~</c> represents null; <c>"null"</c> is a string.
    /// </remarks>
    public bool IsNull => Value is null
        || (Style == ScalarStyle.Plain && Tag is null or YamlTags.Null && CoreSchema.IsNull(Value));

    internal static YamlScalarNode CreatePlain(string value) => new(value) { Style = ScalarStyle.Plain };

    /// <inheritdoc/>
    public override string ToString() => Value ?? "~";

    /// <inheritdoc/>
    public override bool Equals(object? obj)
    {
        if (obj is YamlScalarNode other)
            return Value == other.Value;
        if (obj is string str)
            return Value == str;
        return false;
    }

    /// <inheritdoc/>
    public override int GetHashCode() => Value?.GetHashCode() ?? 0;
}
