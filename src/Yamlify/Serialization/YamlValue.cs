using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using Yamlify.Schema;

namespace Yamlify.Serialization;

/// <summary>
/// Represents an immutable YAML value whose type is only known at runtime.
/// </summary>
/// <remarks>
/// <para>
/// Use it instead of <see cref="object"/> for members with free-form content, such as the values of a Helm chart.
/// It needs no registration in the <see cref="YamlSerializerContext"/>.
/// </para>
/// <para>
/// Scalars are resolved with the YAML 1.2 core schema. Mapping keys are always strings. Tags other than
/// <c>!!str</c> are ignored.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// YamlValue values = YamlValue.Mapping(
///     new("image", "nginx"),
///     new("port", 8080),
///     new("args", YamlValue.Sequence("--verbose", "--dry-run")));
/// </code>
/// </example>
public sealed class YamlValue : IEquatable<YamlValue>
{
    private readonly long _integer;
    private readonly double _float;
    private readonly string? _string;
    private readonly IReadOnlyList<YamlValue> _items = [];
    private readonly IReadOnlyList<KeyValuePair<string, YamlValue>> _properties = [];

    private YamlValue(YamlValueKind kind)
    {
        Kind = kind;
    }

    private YamlValue(long value) : this(YamlValueKind.Integer)
    {
        _integer = value;
    }

    private YamlValue(double value) : this(YamlValueKind.Float)
    {
        _float = value;
    }

    private YamlValue(string value) : this(YamlValueKind.String)
    {
        _string = value;
    }

    private YamlValue(YamlValue[] items) : this(YamlValueKind.Sequence)
    {
        _items = Array.AsReadOnly(items);
    }

    private YamlValue(KeyValuePair<string, YamlValue>[] properties) : this(YamlValueKind.Mapping)
    {
        _properties = Array.AsReadOnly(properties);
    }

    private static readonly YamlValue True = new(YamlValueKind.Boolean);

    private static readonly YamlValue False = new(YamlValueKind.Boolean);

    /// <summary>
    /// Gets the null value.
    /// </summary>
    public static YamlValue Null { get; } = new(YamlValueKind.Null);

    /// <summary>
    /// Gets the kind of this value.
    /// </summary>
    public YamlValueKind Kind { get; }

    /// <summary>
    /// Gets the items of a sequence.
    /// </summary>
    /// <exception cref="InvalidOperationException">The value is not a sequence.</exception>
    public IReadOnlyList<YamlValue> Items => Kind == YamlValueKind.Sequence ? _items : throw WrongKind(YamlValueKind.Sequence);

    /// <summary>
    /// Gets the entries of a mapping in document order.
    /// </summary>
    /// <exception cref="InvalidOperationException">The value is not a mapping.</exception>
    public IReadOnlyList<KeyValuePair<string, YamlValue>> Properties =>
        Kind == YamlValueKind.Mapping ? _properties : throw WrongKind(YamlValueKind.Mapping);

    /// <summary>
    /// Creates a string value.
    /// </summary>
    /// <param name="value">The string, or null for <see cref="Null"/>.</param>
    /// <returns>The value.</returns>
    public static YamlValue Create(string? value) => value is null ? Null : new YamlValue(value);

    /// <summary>
    /// Creates a boolean value.
    /// </summary>
    /// <param name="value">The boolean.</param>
    /// <returns>The value.</returns>
    public static YamlValue Create(bool value) => value ? True : False;

    /// <summary>
    /// Creates an integer value.
    /// </summary>
    /// <param name="value">The integer.</param>
    /// <returns>The value.</returns>
    public static YamlValue Create(long value) => new(value);

    /// <summary>
    /// Creates a floating-point value.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The value.</returns>
    public static YamlValue Create(double value) => new(value);

    /// <summary>
    /// Creates a sequence.
    /// </summary>
    /// <param name="items">The items.</param>
    /// <returns>The sequence.</returns>
    public static YamlValue Sequence(params IEnumerable<YamlValue> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new YamlValue(items.Select(item => item ?? Null).ToArray());
    }

    /// <summary>
    /// Creates a mapping that keeps the order of the entries.
    /// </summary>
    /// <param name="properties">The entries.</param>
    /// <returns>The mapping.</returns>
    /// <exception cref="ArgumentException">Two entries have the same key.</exception>
    public static YamlValue Mapping(params IEnumerable<KeyValuePair<string, YamlValue>> properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        var keys = new HashSet<string>();
        var entries = new List<KeyValuePair<string, YamlValue>>();
        foreach (var (key, value) in properties)
        {
            if (!keys.Add(key))
            {
                throw new ArgumentException($"The key '{key}' occurs more than once.", nameof(properties));
            }

            entries.Add(new(key, value ?? Null));
        }

        return new YamlValue(entries.ToArray());
    }

    /// <summary>
    /// Gets the value of a boolean.
    /// </summary>
    /// <returns>The boolean.</returns>
    /// <exception cref="InvalidOperationException">The value is not a boolean.</exception>
    public bool GetBoolean() => Kind == YamlValueKind.Boolean
        ? ReferenceEquals(this, True)
        : throw WrongKind(YamlValueKind.Boolean);

    /// <summary>
    /// Gets the value of an integer.
    /// </summary>
    /// <returns>The integer.</returns>
    /// <exception cref="InvalidOperationException">The value is not an integer.</exception>
    public long GetInt64() => Kind == YamlValueKind.Integer ? _integer : throw WrongKind(YamlValueKind.Integer);

    /// <summary>
    /// Gets the value of a floating-point number or an integer.
    /// </summary>
    /// <returns>The number.</returns>
    /// <exception cref="InvalidOperationException">The value is not a number.</exception>
    public double GetDouble() => Kind switch
    {
        YamlValueKind.Float => _float,
        YamlValueKind.Integer => _integer,
        _ => throw WrongKind(YamlValueKind.Float)
    };

    /// <summary>
    /// Gets the value of a string.
    /// </summary>
    /// <returns>The string.</returns>
    /// <exception cref="InvalidOperationException">The value is not a string.</exception>
    public string GetString() => _string ?? throw WrongKind(YamlValueKind.String);

    /// <summary>
    /// Looks up an entry of a mapping.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The value of the entry.</param>
    /// <returns>True if the value is a mapping that contains the key.</returns>
    public bool TryGetValue(string key, [NotNullWhen(true)] out YamlValue? value)
    {
        foreach (var property in _properties)
        {
            if (property.Key == key)
            {
                value = property.Value;
                return true;
            }
        }

        value = null;
        return false;
    }

    /// <summary>
    /// Reads the value at the current position and advances the reader past it.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The value.</returns>
    /// <exception cref="YamlException">
    /// The content cannot be represented, because of an alias without a node, a collection used as a key,
    /// a repeated key, or an integer that does not fit into 64 bits.
    /// </exception>
    public static YamlValue Read(ref Utf8YamlReader reader) => Read(ref reader, allowMergeKeys: false);

    /// <summary>
    /// Reads the value at the current position and advances the reader past it.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="allowMergeKeys">
    /// Whether to replace merge keys (<c>&lt;&lt;</c>) by the entries they stand for. Otherwise they are ordinary keys.
    /// </param>
    /// <returns>The value.</returns>
    /// <exception cref="YamlException">
    /// The content cannot be represented, because of an alias without a node, a collection used as a key,
    /// a repeated key, an invalid merge, or an integer that does not fit into 64 bits.
    /// </exception>
    public static YamlValue Read(ref Utf8YamlReader reader, bool allowMergeKeys)
    {
        var resolvedNodes = reader.ResolvesNodes;
        reader.ResolvesNodes = true;
        try
        {
            return ReadNode(ref reader, allowMergeKeys);
        }
        finally
        {
            reader.ResolvesNodes = resolvedNodes;
        }
    }

    private static YamlValue ReadNode(ref Utf8YamlReader reader, bool allowMergeKeys)
    {
        switch (reader.TokenType)
        {
            case YamlTokenType.Scalar:
                var scalar = ReadScalar(ref reader);
                reader.Read();
                return scalar;

            case YamlTokenType.SequenceStart:
                var items = new List<YamlValue>();
                reader.Read();
                while (reader.TokenType != YamlTokenType.SequenceEnd)
                {
                    items.Add(ReadNode(ref reader, allowMergeKeys));
                }

                reader.Read();
                return new YamlValue(items.ToArray());

            case YamlTokenType.MappingStart:
                return ReadMapping(ref reader, allowMergeKeys);

            default:
                throw new YamlException($"Expected a value but found {reader.TokenType}.", reader.TokenStart);
        }
    }

    private static YamlValue ReadMapping(ref Utf8YamlReader reader, bool allowMergeKeys)
    {
        var keys = new HashSet<string>();
        var properties = new List<KeyValuePair<string, YamlValue>>();
        reader.Read();
        while (reader.TokenType != YamlTokenType.MappingEnd)
        {
            if (reader.TokenType != YamlTokenType.Scalar)
            {
                throw new YamlException("Only scalars are supported as mapping keys.", reader.TokenStart);
            }

            if (allowMergeKeys && YamlMergeKeys.TryDefer(ref reader))
            {
                continue;
            }

            var isMerged = YamlMergeKeys.IsMerged(in reader);
            var key = reader.GetString() ?? string.Empty;
            if (!keys.Add(key))
            {
                if (isMerged)
                {
                    reader.Skip();
                    reader.Skip();
                    continue;
                }

                throw new YamlException($"The key '{key}' occurs more than once.", reader.TokenStart);
            }

            reader.Read();
            properties.Add(new(key, ReadNode(ref reader, allowMergeKeys)));
        }

        reader.Read();
        return new YamlValue(properties.ToArray());
    }

    private static YamlValue ReadScalar(ref Utf8YamlReader reader)
    {
        var text = reader.GetString() ?? string.Empty;
        if (reader.ScalarStyle != ScalarStyle.Plain || reader.NodeTag == YamlTags.Str)
        {
            return new YamlValue(text);
        }

        if (CoreSchema.IsNull(text))
        {
            return Null;
        }

        if (CoreSchema.TryGetBoolean(text, out var boolean))
        {
            return Create(boolean);
        }

        if (CoreSchema.TryGetInt64(text, out var integer))
        {
            return new YamlValue(integer);
        }

        if (CoreSchema.Instance.ResolveScalarTag(text) is not (YamlTags.Int or YamlTags.Float))
        {
            return new YamlValue(text);
        }

        // Falling back to a floating-point number would silently change the digits of a large integer.
        if (!CoreSchema.TryGetDouble(text, out var number)
            || text.AsSpan().TrimStart("+-").IndexOfAnyExceptInRange('0', '9') < 0)
        {
            throw new YamlException($"The number '{text}' does not fit into a 64-bit integer.", reader.TokenStart);
        }

        return new YamlValue(number);
    }

    /// <summary>
    /// Writes this value.
    /// </summary>
    /// <param name="writer">The writer.</param>
    public void WriteTo(Utf8YamlWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        switch (Kind)
        {
            case YamlValueKind.Null:
                writer.WriteNull();
                break;

            case YamlValueKind.Boolean:
                writer.WriteBoolean(GetBoolean());
                break;

            case YamlValueKind.Integer:
                writer.WriteNumber(_integer);
                break;

            case YamlValueKind.Float:
                writer.WriteNumber(_float);
                break;

            case YamlValueKind.String:
                writer.WriteString(_string);
                break;

            case YamlValueKind.Sequence:
                writer.WriteSequenceStart();
                foreach (var item in _items)
                {
                    item.WriteTo(writer);
                }

                writer.WriteSequenceEnd();
                break;

            case YamlValueKind.Mapping:
                writer.WriteMappingStart();
                foreach (var (key, value) in _properties)
                {
                    writer.WritePropertyName(key);
                    value.WriteTo(writer);
                }

                writer.WriteMappingEnd();
                break;
        }
    }

    /// <summary>
    /// Compares two values. The order of mapping entries is not significant.
    /// </summary>
    /// <param name="other">The other value.</param>
    /// <returns>True if both values are of the same kind and have the same content.</returns>
    public bool Equals(YamlValue? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (other is null || Kind != other.Kind)
        {
            return false;
        }

        return Kind switch
        {
            YamlValueKind.Null => true,
            YamlValueKind.Boolean => false,
            YamlValueKind.Integer => _integer == other._integer,
            YamlValueKind.Float => _float.Equals(other._float),
            YamlValueKind.String => _string == other._string,
            YamlValueKind.Sequence => _items.SequenceEqual(other._items),
            _ => _properties.Count == other._properties.Count
                && _properties.All(p => other.TryGetValue(p.Key, out var value) && p.Value.Equals(value))
        };
    }

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as YamlValue);

    /// <inheritdoc/>
    public override int GetHashCode() => Kind switch
    {
        YamlValueKind.Boolean => GetBoolean().GetHashCode(),
        YamlValueKind.Integer => _integer.GetHashCode(),
        YamlValueKind.Float => _float.GetHashCode(),
        YamlValueKind.String => _string!.GetHashCode(),
        YamlValueKind.Sequence => HashCode.Combine(Kind, _items.Count),
        YamlValueKind.Mapping => HashCode.Combine(Kind, _properties.Count),
        _ => 0
    };

    /// <summary>
    /// Returns this value as YAML.
    /// </summary>
    /// <returns>The YAML text.</returns>
    public override string ToString()
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8YamlWriter(buffer))
        {
            WriteTo(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    /// <summary>Converts a string, where null becomes <see cref="Null"/>.</summary>
    /// <param name="value">The string.</param>
    public static implicit operator YamlValue(string? value) => Create(value);

    /// <summary>Converts a boolean.</summary>
    /// <param name="value">The boolean.</param>
    public static implicit operator YamlValue(bool value) => Create(value);

    /// <summary>Converts an integer.</summary>
    /// <param name="value">The integer.</param>
    public static implicit operator YamlValue(int value) => Create((long)value);

    /// <summary>Converts an integer.</summary>
    /// <param name="value">The integer.</param>
    public static implicit operator YamlValue(long value) => Create(value);

    /// <summary>Converts a floating-point number.</summary>
    /// <param name="value">The number.</param>
    public static implicit operator YamlValue(double value) => Create(value);

    private InvalidOperationException WrongKind(YamlValueKind expected) =>
        new($"Expected a value of kind {expected} but it is {Kind}.");
}
