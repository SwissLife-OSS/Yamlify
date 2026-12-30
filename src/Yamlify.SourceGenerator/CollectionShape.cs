using System;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Describes how a collection type is enumerated and created.
/// </summary>
internal sealed class CollectionShape
{
    private const string GenericNamespace = "global::System.Collections.Generic.";

    private CollectionShape(ITypeSymbol type, ITypeSymbol? key, ITypeSymbol element, string createdType)
    {
        Type = type;
        Key = key;
        Element = element;
        CreatedType = createdType;
    }

    public ITypeSymbol Type { get; }

    /// <summary>
    /// Gets the type of the keys if the collection is a dictionary.
    /// </summary>
    public ITypeSymbol? Key { get; }

    /// <summary>
    /// Gets the type of the elements, or of the values of a dictionary.
    /// </summary>
    public ITypeSymbol Element { get; }

    /// <summary>
    /// Gets the type that is created when reading. Arrays are built from a list.
    /// </summary>
    public string CreatedType { get; }

    public bool IsArray => Type is IArrayTypeSymbol;

    /// <summary>
    /// Gets the type that is returned by the enumerator.
    /// </summary>
    public string ItemType => Key is null
        ? Element.AnnotatedName()
        : $"{GenericNamespace}KeyValuePair<{Key.AnnotatedName()}, {Element.AnnotatedName()}>";

    /// <summary>
    /// Gets an expression for an empty collection.
    /// </summary>
    public string EmptyExpression => IsArray
        ? $"global::System.Array.Empty<{Element.AnnotatedName()}>()"
        : $"new {CreatedType}()";

    /// <summary>
    /// Gets whether the collection is one of the framework. Collection classes of the user get a converter of
    /// their own, since they can contain themselves.
    /// </summary>
    public bool IsFrameworkType =>
        IsArray || Type.ContainingNamespace.ToDisplayString().StartsWith("System.Collections", StringComparison.Ordinal);

    /// <summary>
    /// Gets whether the type allows adding items to an existing collection.
    /// </summary>
    public bool CanAdd => Type switch
    {
        IArrayTypeSymbol => false,
        { TypeKind: TypeKind.Interface } => Type.MetadataName is "IList`1" or "ICollection`1" or "ISet`1" or "IDictionary`2",
        _ => true
    };

    public static CollectionShape? Find(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return array.Rank == 1
                ? new CollectionShape(type, null, array.ElementType, ListOf(array.ElementType))
                : null;
        }

        if (type is not INamedTypeSymbol named || type.IsValueType)
        {
            return null;
        }

        if (type.TypeKind == TypeKind.Interface)
        {
            return FindForInterface(named);
        }

        if (!named.HasPublicParameterlessConstructor())
        {
            return null;
        }

        if (FindInterface(named, "IDictionary`2") is { } dictionary)
        {
            return new CollectionShape(type, dictionary.TypeArguments[0], dictionary.TypeArguments[1], type.FullName());
        }

        return FindInterface(named, "ICollection`1") is { } collection
            ? new CollectionShape(type, null, collection.TypeArguments[0], type.FullName())
            : null;
    }

    private static CollectionShape? FindForInterface(INamedTypeSymbol type)
    {
        if (!IsGenericCollectionNamespace(type))
        {
            return null;
        }

        var arguments = type.TypeArguments;

        return type.MetadataName switch
        {
            "IList`1" or "IReadOnlyList`1" or "ICollection`1" or "IReadOnlyCollection`1" or "IEnumerable`1" =>
                new CollectionShape(type, null, arguments[0], ListOf(arguments[0])),
            "ISet`1" or "IReadOnlySet`1" =>
                new CollectionShape(type, null, arguments[0], $"{GenericNamespace}HashSet<{arguments[0].AnnotatedName()}>"),
            "IDictionary`2" or "IReadOnlyDictionary`2" =>
                new CollectionShape(
                    type,
                    arguments[0],
                    arguments[1],
                    $"{GenericNamespace}Dictionary<{arguments[0].AnnotatedName()}, {arguments[1].AnnotatedName()}>"),
            _ => null
        };
    }

    private static INamedTypeSymbol? FindInterface(INamedTypeSymbol type, string metadataName) =>
        type.AllInterfaces.FirstOrDefault(candidate =>
            candidate.MetadataName == metadataName && IsGenericCollectionNamespace(candidate));

    private static bool IsGenericCollectionNamespace(ITypeSymbol type) =>
        type.ContainingNamespace?.ToDisplayString() == "System.Collections.Generic";

    private static string ListOf(ITypeSymbol element) => $"{GenericNamespace}List<{element.AnnotatedName()}>";
}
