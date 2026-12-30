using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Reads the properties and fields of a type and their attributes.
/// </summary>
internal static class MemberParser
{
    /// <summary>
    /// Returns the members of a type, with those of the base types first.
    /// </summary>
    public static List<MemberModel> Parse(ITypeSymbol type, ContextOptions options)
    {
        var declaringTypes = type.TypeKind == TypeKind.Interface
            ? type.AllInterfaces.Reverse().Concat([(INamedTypeSymbol)type])
            : type.SelfAndBaseTypes().Reverse();

        var members = new List<MemberModel>();
        foreach (var symbol in declaringTypes.SelectMany(declaringType => declaringType.GetMembers()))
        {
            if (Parse(symbol, options) is not { } member)
            {
                continue;
            }

            // An override or a member that hides another one takes the place of the member of the base type.
            var index = members.FindIndex(other => other.Name == member.Name);
            if (index >= 0)
            {
                members[index] = member;
            }
            else
            {
                members.Add(member);
            }
        }

        return members;
    }

    private static MemberModel? Parse(ISymbol symbol, ContextOptions options)
    {
        if (symbol.DeclaredAccessibility != Accessibility.Public || symbol.IsStatic)
        {
            return null;
        }

        MemberModel member;
        switch (symbol)
        {
            case IPropertySymbol { IsIndexer: false } property:
                var getter = FindAccessor(property, isGetter: true);
                var setter = FindAccessor(property, isGetter: false);
                member = new MemberModel(symbol, property.Type)
                {
                    CanRead = getter is { DeclaredAccessibility: Accessibility.Public },
                    CanSet = setter is { DeclaredAccessibility: Accessibility.Public },
                    IsInitOnly = setter is { IsInitOnly: true },
                    IsRequired = property.IsRequired
                };
                break;
            case IFieldSymbol { IsImplicitlyDeclared: false } field when options.IncludeFields:
                member = new MemberModel(symbol, field.Type)
                {
                    CanRead = true,
                    CanSet = !field.IsReadOnly,
                    IsRequired = field.IsRequired
                };
                break;
            default:
                return null;
        }

        // Such values can neither be kept in a field nor be used as a type argument.
        if (member.Type is { IsRefLikeType: true } or IPointerTypeSymbol or IFunctionPointerTypeSymbol)
        {
            return null;
        }

        member.ExplicitName = symbol.FindMemberAttribute("YamlPropertyNameAttribute")?.Argument<string>(0);
        member.SerializedName = member.ExplicitName ?? options.NamingPolicy.Convert(member.Name);
        member.Order = symbol.FindMemberAttribute("YamlPropertyOrderAttribute")?.Argument<int>(0);
        member.IgnoreCondition = FindIgnoreCondition(symbol);
        member.KeepsNull = symbol.FindMemberAttribute("KeepNullValueAttribute") is not null;
        member.KeepsEmpty = symbol.FindMemberAttribute("KeepEmptyValueAttribute") is not null;
        member.ScalarStyle = symbol.FindMemberAttribute("YamlScalarStyleAttribute")?.Argument<byte>(0);
        member.CollectionStyle = symbol.FindMemberAttribute("YamlCollectionStyleAttribute")?.Argument<byte>(0);
        member.Converter = symbol.FindMemberAttribute("YamlConverterAttribute")?.Argument<INamedTypeSymbol>(0);
        member.Sibling = FindSibling(symbol);

        return member;
    }

    /// <summary>
    /// Finds an accessor. An override can leave out an accessor, which is then the one of the base property.
    /// </summary>
    private static IMethodSymbol? FindAccessor(IPropertySymbol property, bool isGetter)
    {
        for (var current = property; current is not null; current = current.OverriddenProperty)
        {
            if ((isGetter ? current.GetMethod : current.SetMethod) is { } accessor)
            {
                return accessor;
            }
        }

        return null;
    }

    private static IgnoreCondition? FindIgnoreCondition(ISymbol symbol)
    {
        if (symbol.FindMemberAttribute("YamlIgnoreAttribute") is not { } attribute)
        {
            return null;
        }

        return attribute.TryGetNamedArgument("Condition", out var argument) && argument.Value is int condition
            ? (IgnoreCondition)condition
            : IgnoreCondition.Always;
    }

    private static SiblingModel? FindSibling(ISymbol symbol)
    {
        if (symbol.FindMemberAttribute("YamlSiblingDiscriminatorAttribute")?.Argument<string>(0) is not { } name)
        {
            return null;
        }

        var mappings = symbol.GetAttributes()
            .Where(attribute => attribute.AttributeClass.IsYamlify("YamlDiscriminatorMappingAttribute"))
            .Select(attribute => (
                Value: attribute.Argument<string>(0),
                Type: attribute.Argument<INamedTypeSymbol>(1)))
            .Where(mapping => mapping is { Value: not null, Type: not null })
            .Select(mapping => (mapping.Value!, mapping.Type!))
            .ToList();

        return mappings.Count > 0 ? new SiblingModel(name, mappings) : null;
    }
}
