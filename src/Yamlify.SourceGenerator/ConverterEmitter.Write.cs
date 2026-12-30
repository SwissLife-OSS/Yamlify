using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

/// <content>
/// Writes objects as mappings.
/// </content>
internal sealed partial class ConverterEmitter
{
    private void EmitObjectWrite()
    {
        if (_type.Polymorphic is { } polymorphic)
        {
            EmitDerivedTypeWrites(polymorphic);
            if (_type.Symbol.IsAbstract)
            {
                EmitUnknownTypeError("value");
                return;
            }
        }

        _code.Line("writer.WriteMappingStart();");

        var members = OrderMembers();
        var discriminator = _type.Discriminator;
        var discriminatorMember = discriminator is null
            ? null
            : members.FirstOrDefault(member =>
                string.Equals(member.SerializedName, discriminator.Value.Name, StringComparison.OrdinalIgnoreCase));

        if (discriminator is not null
            && (discriminatorMember is null || _context.Options.WritesDiscriminatorFirst))
        {
            EmitDiscriminatorWrite(discriminator.Value);
        }

        foreach (var member in members)
        {
            if (member != discriminatorMember)
            {
                EmitMemberWrite(member);
            }
            else if (!_context.Options.WritesDiscriminatorFirst)
            {
                EmitDiscriminatorWrite(discriminator!.Value);
            }
        }

        _code.Line("writer.WriteMappingEnd();");
    }

    private void EmitDerivedTypeWrites(PolymorphicModel polymorphic)
    {
        var types = polymorphic.DerivedTypes
            .Select(derived => derived.Type)
            .Where(type => !type.IsSame(_type.Symbol));

        foreach (var type in OrderMostDerivedFirst(types))
        {
            var derived = _code.Local("derived");
            using (_code.Block($"if (value is {type.FullName()} {derived})"))
            {
                _code.Line($"{GetConverter(_context.Find(type)!)}.Write(writer, {derived}, options);");
                _code.Line("return;");
            }

            _code.Line();
        }
    }

    /// <summary>
    /// Orders types so that a type comes before the types it derives from. Otherwise the check for the base type
    /// would also match the derived type.
    /// </summary>
    private static IEnumerable<INamedTypeSymbol> OrderMostDerivedFirst(IEnumerable<INamedTypeSymbol> types) =>
        types
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
            .OrderBy(type => type.TypeKind == TypeKind.Interface)
            .ThenByDescending(type => type.SelfAndBaseTypes().Count() + type.AllInterfaces.Length);

    private void EmitDiscriminatorWrite((string Name, string Value) discriminator)
    {
        _code.Line($"writer.WritePropertyName({Literal(discriminator.Name)});");
        _code.Line($"writer.WriteString({Literal(discriminator.Value)});");
    }

    private List<MemberModel> OrderMembers()
    {
        // A reader has to know the value of a discriminator before it can read the property that depends on it.
        var discriminators = new HashSet<string>(
            _type.Members.Where(member => member.Sibling is not null).Select(member => member.Sibling!.MemberName));
        var members = _type.Members.OrderByDescending(member => discriminators.Contains(member.Name));

        members = _type.PropertyOrdering switch
        {
            PropertyOrdering.Alphabetical => members
                .ThenBy(member => member.SerializedName, StringComparer.Ordinal),
            PropertyOrdering.OrderedThenAlphabetical => members
                .ThenBy(member => member.Order ?? int.MaxValue)
                .ThenBy(member => member.Order is null ? member.SerializedName : "", StringComparer.Ordinal),
            _ => members.ThenBy(member => member.Order ?? int.MaxValue)
        };

        return members.ToList();
    }

    private void EmitMemberWrite(MemberModel member)
    {
        var value = member.ValueLocal;
        _code.Line($"var {value} = value.{member.Identifier};");

        var conditions = GetWriteConditions(member, value).ToList();
        if (conditions.Count == 0)
        {
            EmitNameAndValue(member, value);
            return;
        }

        using (_code.Block($"if ({string.Join(" && ", conditions)})"))
        {
            EmitNameAndValue(member, value);
        }
    }

    private IEnumerable<string> GetWriteConditions(MemberModel member, string value)
    {
        var isAlwaysWritten = member.IgnoreCondition is IgnoreCondition.Never;
        var keepsNull = member.KeepsNull || isAlwaysWritten;

        if (!member.CanSet && !isAlwaysWritten)
        {
            yield return "!options.IgnoreReadOnlyProperties";
        }

        if (member.IgnoreCondition is IgnoreCondition.WhenWritingNull or IgnoreCondition.WhenWritingDefault
            && member.Type.CanBeNull())
        {
            yield return $"{value} is not null";
        }
        else if (member.IgnoreCondition is IgnoreCondition.WhenWritingDefault)
        {
            yield return $"!global::System.Collections.Generic.EqualityComparer<{member.Type.FullName()}>.Default.Equals({value}, default({member.Type.FullName()}))";
        }
        else if (member.Type.CanBeNull() && !keepsNull)
        {
            yield return $"({value} is not null || !options.IgnoreNullValues)";
        }

        if (!keepsNull && GetEmptyObjectCondition(member, value) is { } emptyObject)
        {
            yield return $"!(options.IgnoreEmptyObjects && ({emptyObject}))";
        }

        if (!member.KeepsEmpty && !isAlwaysWritten && GetEmptyValueCondition(member, value) is { } emptyValue)
        {
            yield return $"!({emptyValue})";
        }
    }

    /// <summary>
    /// Returns a condition for a value that is an object without any content, or null if this cannot be known.
    /// </summary>
    private string? GetEmptyObjectCondition(MemberModel member, string value)
    {
        if (member.Converter is not null)
        {
            return null;
        }

        IEnumerable<ITypeSymbol> types = member.Sibling is { } sibling && CollectionShape.Find(member.Type) is null
            ? OrderMostDerivedFirst(sibling.Mappings.Select(mapping => mapping.Type))
            : [member.Type.UnwrapNullable()];

        var checks = types
            .Select(_context.Find)
            .Where(type => type is not null && HasEmptyCheck(type))
            .Select(type =>
            {
                var variable = _code.Local("candidate");
                return $"({value} is {type!.FullName} {variable} && {type.ConverterName}.IsEmpty({variable}, options))";
            })
            .ToList();

        return checks.Count > 0 ? string.Join(" || ", checks) : null;
    }

    /// <summary>
    /// Returns a condition for an empty string or collection that is left out with the current options.
    /// </summary>
    private static string? GetEmptyValueCondition(MemberModel member, string value)
    {
        if (member.Type.SpecialType == SpecialType.System_String)
        {
            return $"options.IgnoreEmptyStrings && {value} is \"\"";
        }

        if (member.Type.IsYamlify("YamlValue"))
        {
            return $"__IsEmptyValue({value}, options)";
        }

        return CollectionShape.Find(member.Type) is { } collection
            ? $"options.IgnoreEmptyCollections && {value} is not null && !global::System.Linq.Enumerable.Any<{collection.ItemType}>({value})"
            : null;
    }

    private void EmitNameAndValue(MemberModel member, string value)
    {
        _code.Line(member.ExplicitName is { } name
            ? $"writer.WritePropertyName({Literal(name)});"
            : $"writer.WritePropertyName(__GetName(options, {Literal(member.Name)}, {Literal(member.SerializedName)}));");

        if (member.Converter is null)
        {
            EmitValueWrite(member.Type, value, MemberUsage.Of(member));
            return;
        }

        var write = $"{GetConverterField(member)}.Write(writer, {value}, options);";
        if (!member.Type.CanBeNull() || GetConvertedType(member).IsNullableValueType())
        {
            _code.Line(write);
            return;
        }

        var notNull = _code.Local("value");
        using (_code.Block($"if ({value} is {{ }} {notNull})"))
        {
            _code.Line($"{GetConverterField(member)}.Write(writer, {notNull}, options);");
        }

        using (_code.Block("else"))
        {
            _code.Line("writer.WriteNull();");
        }
    }

    /// <summary>
    /// Returns whether the generated converter of a type can tell if an object has no content. This is not possible
    /// if the object can be of a derived type or is written by a custom converter.
    /// </summary>
    private static bool HasEmptyCheck(TypeModel type) =>
        type is { IsObject: true, CustomConverter: null, Polymorphic: null }
        && !type.Symbol.IsAbstract
        && type.Members.Any(member => member.Type.CanBeNull())
        && !type.Members.Any(member => member.KeepsNull || member.IgnoreCondition is IgnoreCondition.Never);

    private void EmitIsEmpty()
    {
        _code.Line();
        using (_code.Block($"internal static bool IsEmpty({_type.FullName} value, global::Yamlify.Serialization.YamlSerializerOptions options)"))
        {
            // By definition only members that can be null decide whether an object is empty.
            foreach (var member in _type.Members.Where(member => member.Type.CanBeNull()))
            {
                var value = member.ValueLocal;
                _code.Line($"var {value} = value.{member.Identifier};");

                var condition = $"{value} is not null";

                if (!member.KeepsEmpty && GetEmptyValueCondition(member, value) is { } emptyValue)
                {
                    condition += $" && !({emptyValue})";
                }

                using (_code.Block($"if ({condition})"))
                {
                    _code.Line("return false;");
                }
            }

            _code.Line();
            _code.Line("return true;");
        }
    }
}
