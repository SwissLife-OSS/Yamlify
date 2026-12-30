using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Reads the attributes of a serializer context and of the types it uses into a <see cref="ContextModel"/>.
/// </summary>
internal sealed class ContextParser
{
    private const string DefaultDiscriminatorName = "$type";

    // A property with one of these names would hide or duplicate a member that the generated code relies on.
    private static readonly string[] _reservedPropertyNames = ["Default", "Options", "GetTypeInfo"];

    private readonly ContextModel _context;
    private readonly HashSet<string> _converterNames = [];
    private readonly Dictionary<ITypeSymbol, PolymorphicModel> _configuredPolymorphism =
        new(SymbolEqualityComparer.Default);

    private ContextParser(INamedTypeSymbol context)
    {
        _context = new ContextModel(context, ParseOptions(context.FindAttribute("YamlSourceGenerationOptionsAttribute")));
    }

    /// <summary>
    /// Returns the model of a context, or null if no types are listed on it.
    /// </summary>
    public static ContextModel? Parse(INamedTypeSymbol context)
    {
        var parser = new ContextParser(context);
        parser.AddListedTypes();
        if (parser._context.Types.Count == 0)
        {
            return null;
        }

        parser.AssignPropertyNames();
        parser.AddUsedTypes();
        parser.AssignDiscriminators();

        return parser._context;
    }

    private static ContextOptions ParseOptions(AttributeData? attribute)
    {
        var options = new ContextOptions();
        if (attribute is null)
        {
            return options;
        }

        foreach (var argument in attribute.NamedArguments)
        {
            switch (argument.Key, argument.Value.Value)
            {
                case ("PropertyNamingPolicy", int value):
                    options.NamingPolicy = (NamingPolicy)value;
                    AddOption(options.NamingPolicy switch
                    {
                        NamingPolicy.CamelCase => "global::Yamlify.Serialization.YamlNamingPolicy.CamelCase",
                        NamingPolicy.SnakeCase => "global::Yamlify.Serialization.YamlNamingPolicy.SnakeCase",
                        NamingPolicy.KebabCase => "global::Yamlify.Serialization.YamlNamingPolicy.KebabCase",
                        _ => "null"
                    });
                    break;
                case ("PropertyOrdering", int value) when value >= 0:
                    options.PropertyOrdering = (PropertyOrdering)value;
                    break;
                case ("DiscriminatorPosition", int value):
                    options.WritesDiscriminatorFirst = value == 1;
                    break;
                case ("DefaultScalarStyle", byte value):
                    AddOption($"(global::Yamlify.ScalarStyle){value}");
                    break;
                case ("IncludeFields", bool value):
                    options.IncludeFields = value;
                    AddOption(value ? "true" : "false");
                    break;
                case ("AllowMergeKeys", bool value):
                    options.AllowsMergeKeys = value;
                    break;
                case ("GenerationMode", _):
                    break;
                case (_, bool value):
                    AddOption(value ? "true" : "false");
                    break;
                case (_, int value):
                    AddOption(SymbolDisplay.FormatPrimitive(value, quoteStrings: true, useHexadecimalNumbers: false));
                    break;
                case (_, string value):
                    AddOption(SymbolDisplay.FormatLiteral(value, quote: true));
                    break;
            }

            void AddOption(string value) => options.RuntimeOptions.Add($"{argument.Key} = {value}");
        }

        return options;
    }

    private void AddListedTypes()
    {
        var attributes = _context.Symbol.GetAttributes();
        var mappings = FindDerivedTypeMappings(attributes);

        var listed = new List<(ITypeSymbol Type, AttributeData Attribute)>();
        foreach (var attribute in attributes)
        {
            var type = attribute.AttributeClass.IsYamlify("YamlSerializableAttribute`1")
                ? attribute.AttributeClass!.TypeArguments[0]
                : attribute.AttributeClass.IsYamlify("YamlSerializableAttribute")
                    ? attribute.Argument<ITypeSymbol>(0)
                    : null;

            if (type is null or IErrorTypeSymbol or INamedTypeSymbol { IsUnboundGenericType: true }
                || listed.Any(other => other.Type.IsSame(type)))
            {
                continue;
            }

            listed.Add((type, attribute));
            if (FindConfiguredPolymorphism(type, attribute, mappings) is { } polymorphism)
            {
                _configuredPolymorphism.Add(type, polymorphism);
            }
        }

        foreach (var mapping in mappings.Where(mapping => !_configuredPolymorphism.ContainsKey(mapping.Key)))
        {
            _configuredPolymorphism.Add(
                mapping.Key,
                new PolymorphicModel(FindDiscriminatorName(mapping.Key) ?? DefaultDiscriminatorName, mapping.Value));
        }

        foreach (var (type, attribute) in listed)
        {
            var ordering = attribute.TryGetNamedArgument("PropertyOrdering", out var value) && value.Value is int and >= 0
                ? (PropertyOrdering)value.Value
                : _context.Options.PropertyOrdering;

            Add(type, ordering);
        }
    }

    private static Dictionary<ITypeSymbol, List<(string Discriminator, INamedTypeSymbol Type)>> FindDerivedTypeMappings(
        IEnumerable<AttributeData> attributes)
    {
        var mappings = new Dictionary<ITypeSymbol, List<(string, INamedTypeSymbol)>>(SymbolEqualityComparer.Default);
        foreach (var attribute in attributes)
        {
            if (!attribute.AttributeClass.IsYamlify("YamlDerivedTypeMappingAttribute`2")
                || attribute.AttributeClass!.TypeArguments[1] is not INamedTypeSymbol derivedType)
            {
                continue;
            }

            var baseType = attribute.AttributeClass.TypeArguments[0];
            if (!mappings.TryGetValue(baseType, out var derivedTypes))
            {
                mappings.Add(baseType, derivedTypes = []);
            }

            derivedTypes.Add((attribute.Argument<string>(0) ?? derivedType.Name, derivedType));
        }

        return mappings;
    }

    private static PolymorphicModel? FindConfiguredPolymorphism(
        ITypeSymbol type,
        AttributeData attribute,
        Dictionary<ITypeSymbol, List<(string, INamedTypeSymbol)>> mappings)
    {
        var name = attribute.TryGetNamedArgument("TypeDiscriminatorPropertyName", out var nameArgument)
            ? nameArgument.Value as string
            : null;

        if (name is null)
        {
            return null;
        }

        if (mappings.TryGetValue(type, out var derivedTypes))
        {
            return new PolymorphicModel(name, derivedTypes);
        }

        if (!attribute.TryGetNamedArgument("DerivedTypes", out var typesArgument) || typesArgument.IsNull)
        {
            return null;
        }

        var discriminators =
            attribute.TryGetNamedArgument("DerivedTypeDiscriminators", out var argument) && !argument.IsNull
                ? argument.Values
                : ImmutableArray<TypedConstant>.Empty;

        var listed = typesArgument.Values
            .Select((value, index) => (
                Discriminator: index < discriminators.Length ? discriminators[index].Value as string : null,
                Type: value.Value as INamedTypeSymbol))
            .Where(entry => entry.Type is not null)
            .Select(entry => (entry.Discriminator ?? entry.Type!.Name, entry.Type!))
            .ToList();

        return listed.Count > 0 ? new PolymorphicModel(name, listed) : null;
    }

    private static string? FindDiscriminatorName(ITypeSymbol type) =>
        type.FindAttribute("YamlPolymorphicAttribute") is { } attribute
            ? attribute.TryGetNamedArgument("TypeDiscriminatorPropertyName", out var argument)
              && argument.Value is string name
                ? name
                : DefaultDiscriminatorName
            : null;

    private static PolymorphicModel? FindDeclaredPolymorphism(ITypeSymbol type)
    {
        if (FindDiscriminatorName(type) is not { } name)
        {
            return null;
        }

        var derivedTypes = type.GetAttributes()
            .Where(attribute => attribute.AttributeClass.IsYamlify("YamlDerivedTypeAttribute"))
            .Select(attribute => (
                Discriminator: attribute.Argument<string>(1),
                Type: attribute.Argument<INamedTypeSymbol>(0)))
            .Where(entry => entry.Type is not null)
            .Select(entry => (entry.Discriminator ?? entry.Type!.Name, entry.Type!))
            .ToList();

        return derivedTypes.Count > 0 ? new PolymorphicModel(name, derivedTypes) : null;
    }

    private TypeModel Add(ITypeSymbol type, PropertyOrdering ordering)
    {
        // The annotation is not part of the identity of a type and must not appear in typeof or new.
        type = type.IsReferenceType ? type.WithNullableAnnotation(NullableAnnotation.NotAnnotated) : type;

        var model = new TypeModel(type, CreateConverterName(type))
        {
            PropertyOrdering = ordering,
            CustomConverter = FindConverter(type),
            Polymorphic = _configuredPolymorphism.TryGetValue(type, out var configured)
                ? configured
                : FindDeclaredPolymorphism(type)
        };

        if (model.IsObject)
        {
            model.AllMembers = MemberParser.Parse(type, _context.Options);
        }

        _context.Add(model);

        return model;
    }

    private static INamedTypeSymbol? FindConverter(ITypeSymbol type) =>
        type.FindAttribute("YamlConverterAttribute")?.Argument<INamedTypeSymbol>(0);

    private string CreateConverterName(ITypeSymbol type)
    {
        var name = $"{ToIdentifier(type)}Converter";
        var unique = name;
        for (var number = 2; !_converterNames.Add(unique); number++)
        {
            unique = $"{name}{number}";
        }

        return unique;
    }

    private static string ToIdentifier(ITypeSymbol type)
    {
        var name = type.ToDisplayString().Replace(", ", "_").Replace("[]", "Array");
        var builder = new StringBuilder(name.Length);
        foreach (var character in name)
        {
            builder.Append(SyntaxFacts.IsIdentifierPartCharacter(character) ? character : '_');
        }

        return builder.ToString();
    }

    private void AssignPropertyNames()
    {
        foreach (var group in _context.Types.GroupBy(type => ToSimpleName(type.Symbol)))
        {
            var isUnique = group.Count() == 1
                && !_reservedPropertyNames.Contains(group.Key)
                && group.Key != _context.Symbol.Name;

            foreach (var type in group)
            {
                type.ContextPropertyName = isUnique ? group.Key : ToIdentifier(type.Symbol);
            }
        }
    }

    private static string ToSimpleName(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => $"{ToSimpleName(array.ElementType)}Array",
        INamedTypeSymbol { IsGenericType: true } named =>
            named.Name + string.Concat(named.TypeArguments.Select(ToSimpleName)),
        _ => type.Name
    };

    /// <summary>
    /// Adds converters for the types that are not listed on the context but have to be written because of an
    /// attribute on a listed type. The list grows while it is processed.
    /// </summary>
    private void AddUsedTypes()
    {
        for (var i = 0; i < _context.Types.Count; i++)
        {
            var type = _context.Types[i];

            foreach (var (_, derivedType) in type.Polymorphic?.DerivedTypes ?? [])
            {
                AddUnlisted(derivedType, type.PropertyOrdering);
            }

            if (type.Symbol.IsNullableValueType())
            {
                AddUnlisted(type.Symbol.UnwrapNullable(), type.PropertyOrdering);
            }

            if (type.Collection is { } collection)
            {
                AddUsedType(collection.Key, type.PropertyOrdering);
                AddUsedType(collection.Element, type.PropertyOrdering);
            }

            foreach (var member in type.Members)
            {
                foreach (var (_, siblingType) in member.Sibling?.Mappings ?? [])
                {
                    AddUnlisted(siblingType, type.PropertyOrdering);
                }

                if (member.Converter is null)
                {
                    AddUsedType(member.Type, type.PropertyOrdering);
                }
            }
        }
    }

    private void AddUsedType(ITypeSymbol? type, PropertyOrdering ordering)
    {
        type = type?.UnwrapNullable();
        if (type is null || _context.Find(type) is not null)
        {
            return;
        }

        if (FindConverter(type) is not null || _configuredPolymorphism.ContainsKey(type))
        {
            Add(type, ordering);
            return;
        }

        if (CollectionShape.Find(type) is not { } collection)
        {
            return;
        }

        if (!collection.IsFrameworkType)
        {
            Add(type, ordering);
            return;
        }

        AddUsedType(collection.Key, ordering);
        AddUsedType(collection.Element, ordering);
    }

    private void AddUnlisted(ITypeSymbol type, PropertyOrdering ordering)
    {
        if (_context.Find(type) is null)
        {
            Add(type, ordering);
        }
    }

    private void AssignDiscriminators()
    {
        foreach (var type in _context.Types.Where(type => type.IsObject))
        {
            type.Discriminator = FindDiscriminator(type.Symbol);
        }
    }

    private (string, string)? FindDiscriminator(ITypeSymbol type)
    {
        var candidates = type.SelfAndBaseTypes()
            .Concat(type.AllInterfaces)
            .Select(candidate => _configuredPolymorphism.TryGetValue(candidate, out var configured)
                ? configured
                : FindDeclaredPolymorphism(candidate))
            .Concat(_configuredPolymorphism.Values);

        foreach (var candidate in candidates)
        {
            foreach (var (discriminator, derivedType) in candidate?.DerivedTypes ?? [])
            {
                if (derivedType.IsSame(type))
                {
                    return (candidate!.DiscriminatorName, discriminator);
                }
            }
        }

        return null;
    }
}
