using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Generates the converter class of a type.
/// </summary>
internal sealed partial class ConverterEmitter
{
    private readonly CodeWriter _code;
    private readonly ContextModel _context;
    private readonly Compilation _compilation;
    private readonly TypeModel _type;

    private ConverterEmitter(CodeWriter code, ContextModel context, Compilation compilation, TypeModel type)
    {
        _code = code;
        _context = context;
        _compilation = compilation;
        _type = type;
    }

    public static void Emit(CodeWriter code, ContextModel context, Compilation compilation, TypeModel type) =>
        new ConverterEmitter(code, context, compilation, type).Emit();

    /// <summary>
    /// Returns an expression for the converter that reads and writes values of a type.
    /// </summary>
    public static string GetConverter(TypeModel type) =>
        type.CustomConverter is null ? $"{type.ConverterName}.Instance" : $"{type.ConverterName}.Custom";

    private void Emit()
    {
        using (_code.Block($"private sealed class {_type.ConverterName} : global::Yamlify.Serialization.YamlConverter<{_type.FullName}>"))
        {
            // Must stay the first field: the initializers of other converters can refer to it.
            _code.Line($"public static readonly {_type.ConverterName} Instance = new();");
            EmitCustomConverters();
            _code.Line();

            var returnType = _type.Symbol.IsValueType ? _type.FullName : $"{_type.FullName}?";
            using (_code.Block($"public override {returnType} Read(ref global::Yamlify.Utf8YamlReader reader, global::Yamlify.Serialization.YamlSerializerOptions options)"))
            {
                EmitRead();
            }

            _code.Line();
            using (_code.Block($"public override void Write(global::Yamlify.Utf8YamlWriter writer, {_type.FullName} value, global::Yamlify.Serialization.YamlSerializerOptions options)"))
            {
                EmitWrite();
            }

            if (_type.Polymorphic is { } polymorphic)
            {
                EmitReadDiscriminator(polymorphic);
            }

            if (HasEmptyCheck(_type))
            {
                EmitIsEmpty();
            }
        }

        _code.Line();
    }

    private void EmitCustomConverters()
    {
        if (_type.CustomConverter is { } custom)
        {
            var name = custom.FullName();
            _code.Line($"public static readonly {name} Custom = new {name} {{ GeneratedRead = Instance.Read, GeneratedWrite = Instance.Write }};");
        }

        foreach (var member in _type.Members.Where(member => member.Converter is not null))
        {
            var name = member.Converter!.FullName();
            var initializer = _context.Find(GetConvertedType(member)) is { } type
                ? $" {{ GeneratedRead = {type.ConverterName}.Instance.Read, GeneratedWrite = {type.ConverterName}.Instance.Write }}"
                : "()";

            _code.Line($"private static readonly {name} {GetConverterField(member)} = new {name}{initializer};");
        }
    }

    private void EmitRead()
    {
        if (_type.IsObject)
        {
            EmitObjectRead();
            return;
        }

        _code.Line($"{_type.FullName} result = default!;");
        if (_type.Collection is { } collection)
        {
            EmitCollectionRead(collection, "result", MemberUsage.None);
        }
        else
        {
            EmitValueRead(_type.Symbol, "result", MemberUsage.None, ignoreConverter: true);
        }

        _code.Line();
        _code.Line("return result;");
    }

    private void EmitWrite()
    {
        if (_type.IsObject)
        {
            EmitObjectWrite();
        }
        else if (_type.Collection is { } collection)
        {
            EmitCollectionWrite(collection, "value", MemberUsage.None);
        }
        else
        {
            EmitValueWrite(_type.Symbol, "value", MemberUsage.None, ignoreConverter: true);
        }
    }

    private static string GetConverterField(MemberModel member) => $"_converter_{member.Name}";

    /// <summary>
    /// Returns <c>T</c> of the <c>YamlConverter&lt;T&gt;</c> that is used for a member.
    /// </summary>
    private static ITypeSymbol GetConvertedType(MemberModel member) =>
        member.Converter!.SelfAndBaseTypes()
            .FirstOrDefault(type => type.IsYamlify("YamlConverter`1"))
            ?.TypeArguments[0] ?? member.Type;

    private static string Literal(string value) => SymbolDisplay.FormatLiteral(value, quote: true);

    /// <summary>
    /// The settings of a member that apply to its value, or to the elements of the value.
    /// </summary>
    private sealed record MemberUsage(int? ScalarStyle, int? CollectionStyle, SiblingModel? Sibling)
    {
        public static MemberUsage None { get; } = new(null, null, null);

        public static MemberUsage Of(MemberModel member) =>
            new(member.ScalarStyle, member.CollectionStyle, member.Sibling);

        /// <summary>
        /// Returns the settings for the elements of a collection. The type of list elements does not depend on a
        /// sibling property, only that of dictionary values.
        /// </summary>
        public MemberUsage ForElements(CollectionShape collection) =>
            new(ScalarStyle, null, collection.Key is null ? null : Sibling);
    }
}
