using System.Linq;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

/// <content>
/// Reads and writes single values: scalars, collections and values with a converter of their own.
/// </content>
internal sealed partial class ConverterEmitter
{
    private const string AtScalar = "reader.TokenType == global::Yamlify.YamlTokenType.Scalar";
    private const string AtMapping = "reader.TokenType == global::Yamlify.YamlTokenType.MappingStart";
    private const string AtSequence = "reader.TokenType == global::Yamlify.YamlTokenType.SequenceStart";
    private const string InMapping = "reader.TokenType is not (global::Yamlify.YamlTokenType.MappingEnd or global::Yamlify.YamlTokenType.None)";
    private const string ThrowIfMergeKey = "global::Yamlify.Serialization.YamlReadErrors.ThrowIfMergeKey(in reader);";
    private const string InSequence = "reader.TokenType is not (global::Yamlify.YamlTokenType.SequenceEnd or global::Yamlify.YamlTokenType.None)";

    /// <summary>
    /// Emits code that assigns the current value to a variable and moves past it. Null becomes the default value of
    /// the type, except that a collection variable keeps its value. Anything else that does not fit is an error.
    /// </summary>
    private void EmitValueRead(ITypeSymbol type, string target, MemberUsage usage, bool ignoreConverter = false)
    {
        var valueType = type.UnwrapNullable();
        var model = _context.Find(valueType);

        if (usage.Sibling is { } sibling && CollectionShape.Find(type) is null)
        {
            EmitSiblingRead(sibling, target);
        }
        else if (model?.CustomConverter is not null && !ignoreConverter)
        {
            EmitConverterRead(
                type,
                target,
                $"global::Yamlify.Serialization.YamlConverterSafeRead.Read<{valueType.FullName()}>({GetConverter(model)}, ref reader, options)");
        }
        else if (ScalarTypes.Find(valueType) is { } scalar)
        {
            var variable = _code.Local("scalar");
            _code.Line($"{target} = reader.IsNull() ? default({type.FullName()})");
            _code.Line($"    : {AtScalar} && {scalar.Condition(variable)} ? {scalar.Value(variable)}");
            _code.Line($"    : {ThrowUnexpectedValue(scalar.Expected)};");
            _code.Line("reader.Skip();");
        }
        else if (valueType.IsYamlify("YamlValue"))
        {
            _code.Line($"{target} = global::Yamlify.Serialization.YamlValue.Read(ref reader{(_context.Options.AllowsMergeKeys ? ", allowMergeKeys: true" : "")});");
        }
        else if (CollectionShape.Find(type) is { IsFrameworkType: true } collection)
        {
            EmitCollectionRead(collection, target, usage);
        }
        else if (model is not null)
        {
            EmitConverterRead(type, target, $"{GetConverter(model)}.Read(ref reader, options)");
        }
        else
        {
            _code.Line("reader.Skip();");
        }
    }

    private static string ThrowUnexpectedValue(string expected) =>
        $"throw global::Yamlify.Serialization.YamlReadErrors.UnexpectedValue(in reader, {Literal(expected)})";

    /// <summary>
    /// Emits code that moves past the current value if it is null, and throws otherwise.
    /// </summary>
    private void EmitNullRead(string expected)
    {
        using (_code.Block("if (!reader.IsNull())"))
        {
            _code.Line($"{ThrowUnexpectedValue(expected)};");
        }

        _code.Line("reader.Skip();");
    }

    private void EmitConverterRead(ITypeSymbol type, string target, string read)
    {
        if (!type.IsNullableValueType())
        {
            _code.Line($"{target} = {read};");
            return;
        }

        using (_code.Block("if (reader.IsNull())"))
        {
            _code.Line($"{target} = null;");
            _code.Line("reader.Skip();");
        }

        using (_code.Block("else"))
        {
            _code.Line($"{target} = {read};");
        }
    }

    private void EmitSiblingRead(SiblingModel sibling, string target)
    {
        var member = _type.Members.FirstOrDefault(member => member.Name == sibling.MemberName);
        var discriminator = member is null
            ? "(string?)null"
            : $"{member.ValueLocal}{(member.Type.CanBeNull() ? "?" : "")}.ToString()";

        using (_code.Block($"switch ({discriminator})"))
        {
            foreach (var mapping in sibling.Mappings.GroupBy(mapping => mapping.Value).Select(group => group.First()))
            {
                _code.Line($"case {Literal(mapping.Value)}:");
                EmitValueRead(mapping.Type, target, MemberUsage.None);
                _code.Line("break;");
            }

            _code.Line("default:");
            _code.Line("reader.Skip();");
            _code.Line("break;");
        }
    }

    private void EmitCollectionRead(CollectionShape collection, string target, MemberUsage usage)
    {
        var isDictionary = collection.Key is not null;

        using (_code.Block($"if ({(isDictionary ? AtMapping : AtSequence)})"))
        {
            var items = _code.Local("items");
            _code.Line($"var {items} = new {collection.CreatedType}();");
            _code.Line("reader.Read();");

            using (_code.Block($"while ({(isDictionary ? InMapping : InSequence)})"))
            {
                var key = isDictionary ? EmitKeyRead(collection, items) : null;
                var item = _code.Local("item");
                _code.Line($"{collection.Element.AnnotatedName()} {item} = default!;");
                EmitValueRead(collection.Element, item, usage.ForElements(collection));

                // Types such as LinkedList<T> only have these members through the interface.
                _code.Line(isDictionary
                    ? $"{AsDictionary(collection, items)}[{key}] = {item};"
                    : $"((global::System.Collections.Generic.ICollection<{collection.Element.AnnotatedName()}>){items}).Add({item});");
            }

            _code.Line("reader.Read();");
            _code.Line($"{target} = {items}{(collection.IsArray ? ".ToArray()" : "")};");
        }

        using (_code.Block("else"))
        {
            EmitNullRead(isDictionary ? "a mapping" : "a sequence");
        }
    }

    /// <summary>
    /// Emits code that reads the key of a dictionary entry. Entries with an unsupported key type are skipped.
    /// </summary>
    private string EmitKeyRead(CollectionShape collection, string items)
    {
        var type = collection.Key!;
        if (ScalarTypes.Find(type) is not { } scalar)
        {
            _code.Line("reader.Skip();");
            _code.Line("reader.Skip();");
            _code.Line("continue;");
            return $"default({type.FullName()})!";
        }

        var key = _code.Local("key");
        var isMerged = _code.Local("isMerged");
        if (_context.Options.AllowsMergeKeys)
        {
            EmitMergeKeyRead(isMerged);
        }
        else if (type.SpecialType == SpecialType.System_String)
        {
            _code.Line(ThrowIfMergeKey);
        }

        using (_code.Block($"if (!({AtScalar} && {scalar.Condition(key)}))"))
        {
            _code.Line($"{ThrowUnexpectedValue(scalar.Expected)};");
        }

        _code.Line("reader.Read();");
        if (_context.Options.AllowsMergeKeys)
        {
            using (_code.Block($"if ({isMerged} && {AsDictionary(collection, items)}.ContainsKey({scalar.Value(key)}))"))
            {
                _code.Line("reader.Skip();");
                _code.Line("continue;");
            }
        }

        return scalar.Value(key);
    }

    /// <summary>
    /// Returns an expression for a dictionary whose members may only be available through the interface.
    /// </summary>
    private static string AsDictionary(CollectionShape collection, string items) =>
        $"((global::System.Collections.Generic.IDictionary<{collection.Key!.AnnotatedName()}, {collection.Element.AnnotatedName()}>){items})";

    /// <summary>
    /// Emits code at the start of a loop over the entries of a mapping. A merge key is left for the end of the
    /// mapping. For other keys, the variable tells whether they come from a merged mapping.
    /// </summary>
    private void EmitMergeKeyRead(string isMerged)
    {
        using (_code.Block("if (global::Yamlify.Serialization.YamlMergeKeys.TryDefer(ref reader))"))
        {
            _code.Line("continue;");
        }

        _code.Line($"var {isMerged} = global::Yamlify.Serialization.YamlMergeKeys.IsMerged(in reader);");
    }

    private void EmitValueWrite(ITypeSymbol type, string value, MemberUsage usage, bool ignoreConverter = false)
    {
        var valueType = type.UnwrapNullable();
        if (valueType.SpecialType == SpecialType.System_String && _context.Find(valueType)?.CustomConverter is null)
        {
            _code.Line(usage.ScalarStyle is { } style
                ? $"writer.WriteString({value}, (global::Yamlify.ScalarStyle){style});"
                : $"writer.WriteString({value});");
            return;
        }

        if (!type.CanBeNull())
        {
            EmitNonNullWrite(valueType, value, usage, ignoreConverter);
            return;
        }

        var notNull = _code.Local("value");
        using (_code.Block($"if ({value} is {{ }} {notNull})"))
        {
            EmitNonNullWrite(valueType, notNull, usage, ignoreConverter);
        }

        using (_code.Block("else"))
        {
            _code.Line("writer.WriteNull();");
        }
    }

    private void EmitNonNullWrite(ITypeSymbol type, string value, MemberUsage usage, bool ignoreConverter)
    {
        var model = _context.Find(type);

        if (usage.Sibling is { } sibling && CollectionShape.Find(type) is null)
        {
            EmitSiblingWrite(sibling, model, value);
        }
        else if (model?.CustomConverter is not null && !ignoreConverter)
        {
            EmitConverterWrite(model, value);
        }
        else if (ScalarTypes.Find(type) is { } scalar)
        {
            _code.Line(scalar.Write(value));
        }
        else if (type.IsYamlify("YamlValue"))
        {
            _code.Line($"{value}.WriteTo(writer);");
        }
        else if (CollectionShape.Find(type) is { IsFrameworkType: true } collection)
        {
            EmitCollectionWrite(collection, value, usage);
        }
        else if (model is not null)
        {
            EmitConverterWrite(model, value);
        }
        else if (type.SpecialType == SpecialType.System_Object || type.TypeKind == TypeKind.Dynamic)
        {
            _code.Line("throw new global::System.NotSupportedException(\"Values of type 'object' cannot be serialized. Use YamlValue instead.\");");
        }
        else
        {
            _code.Line($"writer.WriteString({value}.ToString());");
        }
    }

    private void EmitConverterWrite(TypeModel model, string value)
    {
        if (!model.Symbol.IsReferenceType)
        {
            _code.Line($"{GetConverter(model)}.Write(writer, {value}, options);");
            return;
        }

        using (_code.Block($"if (global::Yamlify.Serialization.YamlSerializerOptions.CurrentResolver?.IsCycleReference({value}) == true)"))
        {
            _code.Line("writer.WriteNull();");
        }

        using (_code.Block("else"))
        {
            _code.Line($"{GetConverter(model)}.Write(writer, {value}, options);");
        }
    }

    private void EmitSiblingWrite(SiblingModel sibling, TypeModel? declared, string value)
    {
        var keyword = "if";
        foreach (var type in OrderMostDerivedFirst(sibling.Mappings.Select(mapping => mapping.Type)))
        {
            var derived = _code.Local("derived");
            using (_code.Block($"{keyword} ({value} is {type.FullName()} {derived})"))
            {
                _code.Line($"{GetConverter(_context.Find(type)!)}.Write(writer, {derived}, options);");
            }

            keyword = "else if";
        }

        using (_code.Block("else"))
        {
            if (declared is not null && !declared.Symbol.IsAbstract)
            {
                EmitConverterWrite(declared, value);
            }
            else
            {
                EmitUnknownTypeError(value);
            }
        }
    }

    private void EmitUnknownTypeError(string value) =>
        _code.Line($"throw new global::System.InvalidOperationException($\"Type '{{{value}.GetType()}}' is not registered as a derived type and cannot be serialized.\");");

    private void EmitCollectionWrite(CollectionShape collection, string value, MemberUsage usage)
    {
        var style = usage.CollectionStyle is { } collectionStyle ? $"(global::Yamlify.CollectionStyle){collectionStyle}" : "";
        var item = _code.Local("item");
        var kind = collection.Key is null ? "Sequence" : "Mapping";

        _code.Line($"writer.Write{kind}Start({style});");
        using (_code.Block($"foreach (var {item} in {value})"))
        {
            if (collection.Key is null)
            {
                EmitValueWrite(collection.Element, item, usage.ForElements(collection));
            }
            else
            {
                EmitKeyWrite(collection.Key, $"{item}.Key");
                EmitValueWrite(collection.Element, $"{item}.Value", usage.ForElements(collection));
            }
        }

        _code.Line($"writer.Write{kind}End();");
    }

    private void EmitKeyWrite(ITypeSymbol type, string key)
    {
        // The text of a number or boolean would otherwise be quoted to keep it a string.
        var isPlain = type.SpecialType is
            SpecialType.System_Boolean or (>= SpecialType.System_SByte and <= SpecialType.System_Double);
        var text = ScalarTypes.Find(type)?.ToText(key) ?? $"{key}.ToString()";

        _code.Line(isPlain
            ? $"writer.WritePropertyName({text}, global::Yamlify.ScalarStyle.Verbatim);"
            : $"writer.WritePropertyName({text});");
    }
}
