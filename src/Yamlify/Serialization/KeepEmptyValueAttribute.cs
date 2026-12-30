namespace Yamlify.Serialization;

/// <summary>
/// Writes a property even if it holds an empty string or an empty collection and
/// <see cref="YamlSerializerOptions.IgnoreEmptyStrings"/> or
/// <see cref="YamlSerializerOptions.IgnoreEmptyCollections"/> is set.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class KeepEmptyValueAttribute : Attribute
{
}
