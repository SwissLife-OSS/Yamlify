using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Yamlify.SourceGenerator;

/// <content>
/// Reads mappings into objects.
/// </content>
internal sealed partial class ConverterEmitter
{
    private void EmitObjectRead()
    {
        using (_code.Block("if (reader.TokenType != global::Yamlify.YamlTokenType.MappingStart)"))
        {
            EmitNullRead("a mapping");
            _code.Line("return default;");
        }

        _code.Line();

        if (_type.Polymorphic is { } polymorphic)
        {
            EmitPolymorphicRead(polymorphic);
        }

        if (_type.Symbol.IsAbstract || FindConstructor() is not { } constructor)
        {
            if (_type.Polymorphic is null || !_type.Symbol.IsAbstract)
            {
                _code.Line("reader.Skip();");
                _code.Line("return default;");
            }

            return;
        }

        var arguments = constructor.Parameters.Select(parameter => (Parameter: parameter, Member: FindMember(parameter))).ToList();
        var siblings = _type.Members.Select(member => member.Sibling?.MemberName).ToList();
        var members = _type.Members
            .Where(member => member.CanSet
                || member.CanFill
                || arguments.Any(argument => argument.Member == member)
                || siblings.Contains(member.Name))
            .ToList();

        // A member with this name takes the key for itself.
        var hasMergeKeys = members.All(member => member.SerializedName != "<<");
        var mergesKeys = hasMergeKeys && _context.Options.AllowsMergeKeys;

        foreach (var member in members)
        {
            var parameter = arguments.FirstOrDefault(argument => argument.Member == member).Parameter;
            _code.Line($"{member.Type.AnnotatedName()} {member.ValueLocal} = {GetInitialValue(member, parameter)};");
            _code.Line($"var {member.IsSetLocal} = false;");
            if (mergesKeys)
            {
                _code.Line($"var {member.IsSeenLocal} = false;");
                if (member.Sibling is not null)
                {
                    _code.Line($"var {member.IsEarlyLocal} = false;");
                }
            }
        }

        _code.Line("reader.Read();");
        using (_code.Block($"while ({InMapping})"))
        {
            using (_code.Block($"if (!({AtScalar}))"))
            {
                _code.Line("reader.Skip();");
                _code.Line("reader.Skip();");
                _code.Line("continue;");
            }

            if (mergesKeys)
            {
                EmitMergeKeyRead("isMerged");
            }
            else if (hasMergeKeys)
            {
                _code.Line(ThrowIfMergeKey);
            }

            _code.Line("var name = reader.GetString();");
            _code.Line("reader.Read();");
            using (_code.Block("switch (name)"))
            {
                EmitMemberCases(members, mergesKeys);
                _code.Line("default:");
                _code.Line("reader.Skip();");
                _code.Line("break;");
            }
        }

        _code.Line("reader.Read();");
        _code.Line();
        EmitCreation(constructor, arguments, members);
    }

    /// <summary>
    /// Finds the constructor for reading. The parameterless one is preferred, unless the type is a struct with
    /// values that only another constructor can set.
    /// </summary>
    private IMethodSymbol? FindConstructor()
    {
        var constructors = ((INamedTypeSymbol)_type.Symbol).InstanceConstructors
            .Where(constructor => constructor.DeclaredAccessibility == Accessibility.Public)
            .OrderByDescending(constructor => constructor.Parameters.Length)
            .ToList();

        var parameterless = constructors.FirstOrDefault(constructor => constructor.Parameters.Length == 0);
        var longest = constructors.FirstOrDefault();

        var needsParameters = _type.Symbol.IsValueType
            && longest is not null
            && longest.Parameters.Any(parameter => FindMember(parameter) is { CanSet: false });

        return needsParameters ? longest : parameterless ?? longest;
    }

    private MemberModel? FindMember(IParameterSymbol parameter) =>
        _type.Members.FirstOrDefault(member =>
            string.Equals(member.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)
            && (member.Type.UnwrapNullable().IsSame(parameter.Type)
                || _compilation.ClassifyCommonConversion(member.Type, parameter.Type) is { IsImplicit: true }));

    private static string GetInitialValue(MemberModel member, IParameterSymbol? parameter)
    {
        if (parameter is { HasExplicitDefaultValue: true } && parameter.Type.UnwrapNullable().IsSame(member.Type.UnwrapNullable()))
        {
            return FormatDefaultValue(parameter);
        }

        return CollectionShape.Find(member.Type)?.EmptyExpression ?? "default!";
    }

    private static string FormatDefaultValue(IParameterSymbol parameter)
    {
        var value = parameter.HasExplicitDefaultValue ? parameter.ExplicitDefaultValue : null;
        var type = parameter.Type.FullName();
        var literal = value switch
        {
            null => null,
            string text => Literal(text),
            char character => SymbolDisplay.FormatLiteral(character, quote: true),
            bool boolean => boolean ? "true" : "false",
            decimal number => number.ToString(CultureInfo.InvariantCulture) + "m",
            double.NaN or float.NaN => "double.NaN",
            double.PositiveInfinity or float.PositiveInfinity => "double.PositiveInfinity",
            double.NegativeInfinity or float.NegativeInfinity => "double.NegativeInfinity",
            double number => number.ToString("R", CultureInfo.InvariantCulture) + "d",
            float number => number.ToString("R", CultureInfo.InvariantCulture) + "f",
            IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
            _ => null
        };

        return literal is null ? $"default({type})!" : $"({type})({literal})";
    }

    /// <summary>
    /// Emits the cases for all names under which a member is found. Besides the name that is written, these are the
    /// C# name and its variants for the known naming policies, as long as no other member uses them.
    /// </summary>
    private void EmitMemberCases(List<MemberModel> members, bool mergesKeys)
    {
        var names = new Dictionary<string, MemberModel>(StringComparer.Ordinal);
        foreach (var member in members)
        {
            AddName(member, member.SerializedName);
        }

        foreach (var member in members)
        {
            AddName(member, member.Name);
            AddName(member, NamingPolicy.KebabCase.Convert(member.Name));
            AddName(member, NamingPolicy.CamelCase.Convert(member.Name));
            AddName(member, NamingPolicy.SnakeCase.Convert(member.Name));
        }

        foreach (var member in members)
        {
            var labels = names.Where(name => name.Value == member).Select(name => name.Key).ToList();
            if (labels.Count == 0)
            {
                continue;
            }

            foreach (var label in labels)
            {
                _code.Line($"case {Literal(label)}:");
            }

            if (mergesKeys)
            {
                EmitMergeCheck(member, members);
            }

            EmitMemberRead(member);
            _code.Line("break;");
        }

        void AddName(MemberModel member, string name)
        {
            if (!names.ContainsKey(name))
            {
                names.Add(name, member);
            }
        }
    }

    /// <summary>
    /// Emits code that skips a merged value if the object has one of its own.
    /// </summary>
    private void EmitMergeCheck(MemberModel member, List<MemberModel> members)
    {
        using (_code.Block($"if (isMerged && {member.IsSeenLocal})"))
        {
            _code.Line("reader.Skip();");
            _code.Line("break;");
        }

        // Merged entries come last. A value whose type depends on one of them was skipped before the type was known.
        foreach (var dependent in members.Where(other => other.Sibling?.MemberName == member.Name))
        {
            using (_code.Block($"if (isMerged && {dependent.IsEarlyLocal})"))
            {
                var message = $"The type of '{dependent.SerializedName}' depends on '{member.SerializedName}', which must not come from a merged mapping if '{dependent.SerializedName}' does not.";
                _code.Line($"throw new global::Yamlify.YamlException({Literal(message)}, reader.TokenStart);");
            }
        }

        if (members.FirstOrDefault(other => other.Name == member.Sibling?.MemberName) is { } discriminator)
        {
            _code.Line($"{member.IsEarlyLocal} = !{discriminator.IsSeenLocal} && !reader.IsNull();");
        }

        _code.Line($"{member.IsSeenLocal} = true;");
    }

    private void EmitMemberRead(MemberModel member)
    {
        // A null for a reference type leaves the value from the constructor in place, unless null is significant.
        if (member.KeepsNull && CollectionShape.Find(member.Type) is not null)
        {
            using (_code.Block("if (reader.IsNull())"))
            {
                _code.Line($"{member.ValueLocal} = null!;");
            }
        }

        if (member.Converter is null)
        {
            EmitValueRead(member.Type, member.ValueLocal, MemberUsage.Of(member));
        }
        else
        {
            var convertedType = GetConvertedType(member);
            var read = $"global::Yamlify.Serialization.YamlConverterSafeRead.Read<{convertedType.FullName()}>({GetConverterField(member)}, ref reader, options)";
            if (convertedType.IsNullableValueType())
            {
                _code.Line($"{member.ValueLocal} = {read};");
            }
            else
            {
                EmitConverterRead(member.Type, member.ValueLocal, read);
            }
        }

        _code.Line(member.KeepsNull || !member.Type.CanBeNull() || member.Type.IsValueType
            ? $"{member.IsSetLocal} = true;"
            : $"{member.IsSetLocal} = {member.ValueLocal} is not null;");
    }

    private void EmitCreation(
        IMethodSymbol constructor,
        List<(IParameterSymbol Parameter, MemberModel? Member)> arguments,
        List<MemberModel> members)
    {
        var requiredNames = constructor.GetAttributes().Any(attribute =>
            attribute.AttributeClass?.ToDisplayString() == "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute")
            ? []
            : FindRequiredNames();

        var creation = $"new {_type.FullName}({string.Join(", ", arguments.Select(GetArgument))})";
        var others = members
            .Where(member => member.CanSet
                && !requiredNames.Contains(member.Name)
                && arguments.All(argument => argument.Member != member))
            .ToList();

        var initializers = requiredNames
            .Select(name => members.FirstOrDefault(member => member.Name == name && member.CanSet) is { } member
                ? $"@{name} = {member.ValueLocal}"
                : $"@{name} = default!")
            .ToList();

        var initOnly = others.Where(member => member.IsInitOnly).ToList();
        if (initOnly.Count > 0)
        {
            // Init-only properties have to be set in any case. A second object provides the values for those that
            // are not in the YAML.
            var required = string.Join(", ", requiredNames.Select(name => $"@{name} = default!"));
            _code.Line($"var _defaults = {creation} {{ {required} }};");
            initializers.AddRange(initOnly.Select(member =>
                $"{member.Identifier} = {member.IsSetLocal} ? {member.ValueLocal} : _defaults.{member.Identifier}"));
        }

        _code.Line(initializers.Count > 0
            ? $"var result = {creation} {{ {string.Join(", ", initializers)} }};"
            : $"var result = {creation};");

        foreach (var member in others.Where(member => !member.IsInitOnly))
        {
            using (_code.Block($"if ({member.IsSetLocal})"))
            {
                _code.Line($"result.{member.Identifier} = {member.ValueLocal};");
            }

            // Such types often have collections without an initializer.
            if ((requiredNames.Count > 0 || arguments.Count > 0)
                && !member.KeepsNull
                && member.Type.NullableAnnotation != NullableAnnotation.Annotated
                && CollectionShape.Find(member.Type) is { } collection)
            {
                _code.Line($"result.{member.Identifier} ??= {collection.EmptyExpression};");
            }
        }

        foreach (var member in members.Where(member => member.CanFill && arguments.All(argument => argument.Member != member)))
        {
            EmitFill(member);
        }

        _code.Line();
        _code.Line("return result;");
    }

    /// <summary>
    /// Emits code that replaces the items of a collection without a setter.
    /// </summary>
    private void EmitFill(MemberModel member)
    {
        var collection = CollectionShape.Find(member.Type)!;
        var target = _code.Local("target");
        var item = _code.Local("item");
        var condition = $"{member.ValueLocal} is not null && (object?)result.{member.Identifier} is global::System.Collections.Generic.ICollection<{collection.ItemType}> {{ IsReadOnly: false }} {target}";

        using (_code.Block($"if ({member.IsSetLocal} && {condition})"))
        {
            _code.Line($"{target}.Clear();");
            using (_code.Block($"foreach (var {item} in {member.ValueLocal})"))
            {
                _code.Line($"{target}.Add({item});");
            }
        }
    }

    private static string GetArgument((IParameterSymbol Parameter, MemberModel? Member) argument)
    {
        var (parameter, member) = argument;
        if (member is null)
        {
            return FormatDefaultValue(parameter);
        }

        return member.Type.IsNullableValueType() && !parameter.Type.CanBeNull()
            ? $"{member.ValueLocal}.GetValueOrDefault()"
            : member.ValueLocal;
    }

    /// <summary>
    /// Finds the names of all members that an object initializer has to set, also those that are not serialized.
    /// </summary>
    private List<string> FindRequiredNames() =>
        _type.Symbol.SelfAndBaseTypes()
            .SelectMany(type => type.GetMembers())
            .Where(member => member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true })
            .Select(member => member.Name)
            .Distinct()
            .ToList();

    private void EmitPolymorphicRead(PolymorphicModel polymorphic)
    {
        _code.Line("var discriminator = __ReadDiscriminator(reader);");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (value, type) in polymorphic.DerivedTypes)
        {
            if (type.IsSame(_type.Symbol) || !seen.Add(value))
            {
                continue;
            }

            using (_code.Block($"if (string.Equals(discriminator, {Literal(value)}, global::System.StringComparison.OrdinalIgnoreCase))"))
            {
                _code.Line($"return {GetConverter(_context.Find(type)!)}.Read(ref reader, options);");
            }

            _code.Line();
        }

        if (!_type.Symbol.IsAbstract)
        {
            return;
        }

        var name = Literal($"Missing extension type discriminator '{polymorphic.DiscriminatorName}' for polymorphic deserialization of {_type.Symbol.ToDisplayString()}");
        _code.Line($"throw new global::System.InvalidOperationException(discriminator is null ? {name} : $\"Unknown extension type: {{discriminator}}\");");
    }

    /// <summary>
    /// Emits a method that looks for the discriminator without moving the reader of the caller, since the
    /// discriminator can come after properties that only the derived type knows.
    /// </summary>
    private void EmitReadDiscriminator(PolymorphicModel polymorphic)
    {
        _code.Line();
        using (_code.Block("private static string? __ReadDiscriminator(global::Yamlify.Utf8YamlReader reader)"))
        {
            _code.Line("reader.Read();");
            using (_code.Block($"while ({InMapping})"))
            {
                if (_context.Options.AllowsMergeKeys)
                {
                    using (_code.Block("if (global::Yamlify.Serialization.YamlMergeKeys.TryDefer(ref reader))"))
                    {
                        _code.Line("continue;");
                    }
                }
                else
                {
                    _code.Line(ThrowIfMergeKey);
                }

                _code.Line($"var isDiscriminator = {AtScalar} && reader.GetString() == {Literal(polymorphic.DiscriminatorName)};");
                _code.Line("reader.Skip();");
                using (_code.Block("if (isDiscriminator)"))
                {
                    _code.Line("return reader.GetString();");
                }

                _code.Line("reader.Skip();");
            }

            _code.Line();
            _code.Line("return null;");
        }
    }
}
