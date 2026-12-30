using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor AlphabeticalOrderingConflict = Create(
        "YAML001",
        "Property ordering conflict",
        "Property '{0}' in type '{1}' has [YamlPropertyOrder] attribute, but the serializer context uses alphabetical property ordering. Remove the attribute or switch to declaration order.",
        DiagnosticSeverity.Error);

    public static readonly DiagnosticDescriptor UntypedMember = Create(
        "YAML002",
        "Untyped member",
        "'{0}' in type '{1}' uses 'object' or 'dynamic', which cannot be serialized without reflection. Use a specific type, use YamlValue for free-form content, or add [YamlConverter] or [YamlIgnore].",
        DiagnosticSeverity.Error);

    public static readonly DiagnosticDescriptor UnregisteredType = Create(
        "YAML003",
        "Type is not registered",
        "Type '{0}' used by '{1}' is not registered with the serializer context. It is ignored when reading and written with ToString(). Add [YamlSerializable] for the type to the context.",
        DiagnosticSeverity.Warning);

    public static readonly DiagnosticDescriptor DuplicateName = Create(
        "YAML004",
        "Duplicate property name",
        "More than one property of type '{1}' is serialized as '{0}'. Give each property its own name with [YamlPropertyName].",
        DiagnosticSeverity.Error);

    public static readonly DiagnosticDescriptor UnknownSiblingDiscriminator = Create(
        "YAML005",
        "Unknown sibling discriminator",
        "The [YamlSiblingDiscriminator] on '{1}' refers to '{0}', which is not a serialized property of the same type",
        DiagnosticSeverity.Error);

    private static DiagnosticDescriptor Create(string id, string title, string message, DiagnosticSeverity severity) =>
        new(id, title, message, "Yamlify", severity, isEnabledByDefault: true);
}
