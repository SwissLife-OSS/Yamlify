using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Reports types and members that cannot be serialized as they are.
/// </summary>
internal sealed class ContextValidator
{
    private readonly ContextModel _context;
    private readonly List<DiagnosticInfo> _diagnostics = [];

    private ContextValidator(ContextModel context)
    {
        _context = context;
    }

    public static ImmutableArray<DiagnosticInfo> Validate(ContextModel context)
    {
        var validator = new ContextValidator(context);
        foreach (var type in context.Types)
        {
            validator.Validate(type);
        }

        return validator._diagnostics.Distinct().ToImmutableArray();
    }

    private void Validate(TypeModel type)
    {
        // The converter of the user decides what is read and written.
        if (type.CustomConverter is not null)
        {
            return;
        }

        if (type.Collection is { } collection)
        {
            ValidateElements(collection, type, null);
            return;
        }

        if (!type.IsObject)
        {
            ValidateUsage(type.Symbol, type, null);
            return;
        }

        foreach (var member in type.Members)
        {
            ValidateMember(type, member);
        }

        foreach (var group in type.Members.GroupBy(member => member.SerializedName).Where(group => group.Count() > 1))
        {
            Report(Diagnostics.DuplicateName, group.Last().Symbol, group.Key, type);
        }
    }

    private void ValidateMember(TypeModel type, MemberModel member)
    {
        if (member.Order is not null && type.PropertyOrdering == PropertyOrdering.Alphabetical)
        {
            Report(Diagnostics.AlphabeticalOrderingConflict, member.Symbol, member.Name, type);
        }

        if (member.Sibling is { } sibling)
        {
            if (type.Members.All(other => other.Name != sibling.MemberName))
            {
                _diagnostics.Add(DiagnosticInfo.Create(
                    Diagnostics.UnknownSiblingDiscriminator,
                    FindLocation(member.Symbol),
                    sibling.MemberName,
                    member.Name));
            }

            return;
        }

        if (member.Converter is null)
        {
            ValidateUsage(member.Type, type, member.Symbol);
        }
    }

    private void ValidateUsage(ITypeSymbol usedType, TypeModel type, ISymbol? member)
    {
        usedType = usedType.UnwrapNullable();

        if (usedType.SpecialType == SpecialType.System_Object || usedType.TypeKind == TypeKind.Dynamic)
        {
            Report(Diagnostics.UntypedMember, member, member?.Name ?? type.Symbol.ToDisplayString(), type);
            return;
        }

        // Collection classes of the user have a converter of their own and are validated with it.
        if (CollectionShape.Find(usedType) is { IsFrameworkType: true } collection
            && _context.Find(usedType)?.CustomConverter is null)
        {
            ValidateElements(collection, type, member);
            return;
        }

        if (_context.Find(usedType) is null
            && ScalarTypes.Find(usedType) is null
            && !usedType.IsYamlify("YamlValue"))
        {
            _diagnostics.Add(DiagnosticInfo.Create(
                Diagnostics.UnregisteredType,
                FindLocation(member),
                usedType.ToDisplayString(),
                member is null ? type.Symbol.ToDisplayString() : $"{type.Symbol.ToDisplayString()}.{member.Name}"));
        }
    }

    private void ValidateElements(CollectionShape collection, TypeModel type, ISymbol? member)
    {
        ValidateUsage(collection.Element, type, member);
        if (collection.Key is not null)
        {
            ValidateUsage(collection.Key, type, member);
        }
    }

    private void Report(DiagnosticDescriptor descriptor, ISymbol? member, string name, TypeModel type) =>
        _diagnostics.Add(DiagnosticInfo.Create(descriptor, FindLocation(member), name, type.Symbol.ToDisplayString()));

    private Location? FindLocation(ISymbol? member) =>
        (member?.Locations ?? ImmutableArray<Location>.Empty).Concat(_context.Symbol.Locations).FirstOrDefault(location => location.IsInSource);
}
