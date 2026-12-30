using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

internal static class SymbolExtensions
{
    private const string SerializationNamespace = "Yamlify.Serialization";

    private static readonly SymbolDisplayFormat FullNameFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>
    /// Gets the name of the type for use in generated code. The nullable annotation of the type itself is left out
    /// for reference types, because <c>typeof</c> and <c>new</c> do not allow it.
    /// </summary>
    public static string FullName(this ITypeSymbol type) =>
        (type.IsReferenceType ? type.WithNullableAnnotation(NullableAnnotation.NotAnnotated) : type)
        .ToDisplayString(FullNameFormat);

    /// <summary>
    /// Gets the name of the type including its nullable annotation.
    /// </summary>
    public static string AnnotatedName(this ITypeSymbol type) => type.ToDisplayString(FullNameFormat);

    /// <summary>
    /// Returns whether the type is the type of the library with the given name.
    /// </summary>
    public static bool IsYamlify(this ITypeSymbol? type, string metadataName) =>
        type is not null
        && type.MetadataName == metadataName
        && type.ContainingNamespace?.ToDisplayString() == SerializationNamespace;

    public static AttributeData? FindAttribute(this ISymbol symbol, string metadataName) =>
        symbol.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass.IsYamlify(metadataName));

    /// <summary>
    /// Finds an attribute on a property or field. An override without the attribute takes it from the property
    /// it overrides.
    /// </summary>
    public static AttributeData? FindMemberAttribute(this ISymbol? member, string metadataName)
    {
        while (member is not null)
        {
            if (member.FindAttribute(metadataName) is { } attribute)
            {
                return attribute;
            }

            member = (member as IPropertySymbol)?.OverriddenProperty;
        }

        return null;
    }

    /// <summary>
    /// Returns the value of a constructor argument, or the default if there is no such argument.
    /// </summary>
    public static T? Argument<T>(this AttributeData attribute, int index) =>
        attribute.ConstructorArguments.Length > index
        && attribute.ConstructorArguments[index] is { Kind: not TypedConstantKind.Array, Value: T value }
            ? value
            : default;

    public static bool TryGetNamedArgument(this AttributeData attribute, string name, out TypedConstant value)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name)
            {
                value = argument.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    public static bool IsNullableValueType(this ITypeSymbol type) =>
        type.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

    /// <summary>
    /// Returns <c>T</c> for <c>T?</c> if it is a value type, and otherwise the type itself.
    /// </summary>
    public static ITypeSymbol UnwrapNullable(this ITypeSymbol type) =>
        type.IsNullableValueType() ? ((INamedTypeSymbol)type).TypeArguments[0] : type;

    public static bool CanBeNull(this ITypeSymbol type) => !type.IsValueType || type.IsNullableValueType();

    /// <summary>
    /// Returns the type followed by its base types, without <see cref="object"/>.
    /// </summary>
    public static IEnumerable<INamedTypeSymbol> SelfAndBaseTypes(this ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            if (current.SpecialType != SpecialType.System_Object)
            {
                yield return current;
            }
        }
    }

    public static bool IsSame(this ITypeSymbol type, ITypeSymbol other) =>
        SymbolEqualityComparer.Default.Equals(type, other);

    /// <summary>
    /// Returns whether the type can be used in the signature of a public member.
    /// </summary>
    public static bool IsPubliclyAccessible(this ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return array.ElementType.IsPubliclyAccessible();
        }

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.NotApplicable))
            {
                return false;
            }
        }

        return type is not INamedTypeSymbol named || named.TypeArguments.All(IsPubliclyAccessible);
    }

    public static bool HasPublicParameterlessConstructor(this INamedTypeSymbol type) =>
        type is { IsAbstract: false, TypeKind: TypeKind.Class or TypeKind.Struct }
        && type.InstanceConstructors.Any(constructor =>
            constructor.Parameters.Length == 0 && constructor.DeclaredAccessibility == Accessibility.Public);
}
