using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Mirrors <c>Yamlify.Serialization.YamlPropertyOrdering</c>.
/// </summary>
internal enum PropertyOrdering
{
    DeclarationOrder = 0,
    Alphabetical = 1,
    OrderedThenAlphabetical = 2
}

/// <summary>
/// Mirrors <c>Yamlify.Serialization.YamlIgnoreCondition</c>.
/// </summary>
internal enum IgnoreCondition
{
    Always = 0,
    WhenWritingNull = 1,
    WhenWritingDefault = 2,
    Never = 3
}

/// <summary>
/// A class derived from <c>YamlSerializerContext</c> and the types it can serialize.
/// </summary>
internal sealed class ContextModel(INamedTypeSymbol symbol, ContextOptions options)
{
    private readonly Dictionary<ITypeSymbol, TypeModel> _types = new(SymbolEqualityComparer.Default);

    public INamedTypeSymbol Symbol { get; } = symbol;

    public ContextOptions Options { get; } = options;

    /// <summary>
    /// Gets all types that need a converter, in a stable order. The first ones are those listed on the context.
    /// </summary>
    public List<TypeModel> Types { get; } = [];

    public TypeModel? Find(ITypeSymbol type) => _types.TryGetValue(type, out var model) ? model : null;

    public void Add(TypeModel type)
    {
        _types.Add(type.Symbol, type);
        Types.Add(type);
    }
}

/// <summary>
/// The values of <c>[YamlSourceGenerationOptions]</c>.
/// </summary>
internal sealed class ContextOptions
{
    public NamingPolicy NamingPolicy { get; set; } = NamingPolicy.KebabCase;

    public PropertyOrdering PropertyOrdering { get; set; }

    public bool IncludeFields { get; set; }

    public bool WritesDiscriminatorFirst { get; set; }

    public bool AllowsMergeKeys { get; set; }

    /// <summary>
    /// Gets the assignments for the <c>YamlSerializerOptions</c> of the context that differ from the defaults.
    /// </summary>
    public List<string> RuntimeOptions { get; } = [];
}

/// <summary>
/// A type for which a converter is generated.
/// </summary>
internal sealed class TypeModel(ITypeSymbol symbol, string converterName)
{
    public ITypeSymbol Symbol { get; } = symbol;

    public string FullName { get; } = symbol.FullName();

    /// <summary>
    /// Gets the name of the generated converter class.
    /// </summary>
    public string ConverterName { get; } = converterName;

    /// <summary>
    /// Gets the name of the property of the context, or null if the type is not listed on the context and only
    /// used by one that is.
    /// </summary>
    public string? ContextPropertyName { get; set; }

    public PropertyOrdering PropertyOrdering { get; set; }

    /// <summary>
    /// Gets the class from <c>[YamlConverter]</c> on the type.
    /// </summary>
    public INamedTypeSymbol? CustomConverter { get; set; }

    /// <summary>
    /// Gets the derived types that are told apart by a discriminator.
    /// </summary>
    public PolymorphicModel? Polymorphic { get; set; }

    /// <summary>
    /// Gets the discriminator that is written for this type.
    /// </summary>
    public (string Name, string Value)? Discriminator { get; set; }

    public CollectionShape? Collection { get; } = CollectionShape.Find(symbol);

    /// <summary>
    /// Gets all public properties and included fields, also those that are ignored.
    /// </summary>
    public List<MemberModel> AllMembers { get; set; } = [];

    /// <summary>
    /// Gets the properties and fields that are read and written.
    /// </summary>
    public IEnumerable<MemberModel> Members => AllMembers.Where(member => member.IsSerialized);

    /// <summary>
    /// Gets whether the type is written as a mapping of its members.
    /// </summary>
    public bool IsObject { get; } =
        symbol is INamedTypeSymbol { SpecialType: SpecialType.None, TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface }
        && !symbol.IsNullableValueType()
        && !symbol.IsYamlify("YamlValue")
        && ScalarTypes.Find(symbol) is null
        && CollectionShape.Find(symbol) is null;
}

/// <summary>
/// The derived types of a base type or interface together with their discriminators.
/// </summary>
internal sealed class PolymorphicModel(
    string discriminatorName,
    IReadOnlyList<(string Discriminator, INamedTypeSymbol Type)> derivedTypes)
{
    public string DiscriminatorName { get; } = discriminatorName;

    public IReadOnlyList<(string Discriminator, INamedTypeSymbol Type)> DerivedTypes { get; } = derivedTypes;
}

/// <summary>
/// Selects the type of a property from the value of another property of the same object.
/// </summary>
internal sealed class SiblingModel(
    string memberName,
    IReadOnlyList<(string Value, INamedTypeSymbol Type)> mappings)
{
    public string MemberName { get; } = memberName;

    public IReadOnlyList<(string Value, INamedTypeSymbol Type)> Mappings { get; } = mappings;
}

/// <summary>
/// A property or field of a serialized type.
/// </summary>
internal sealed class MemberModel(ISymbol symbol, ITypeSymbol type)
{
    public ISymbol Symbol { get; } = symbol;

    public string Name => Symbol.Name;

    public ITypeSymbol Type { get; } = type;

    /// <summary>
    /// Gets the name from <c>[YamlPropertyName]</c>.
    /// </summary>
    public string? ExplicitName { get; set; }

    /// <summary>
    /// Gets the name that is written with the naming policy of the context.
    /// </summary>
    public string SerializedName { get; set; } = "";

    public int? Order { get; set; }

    public IgnoreCondition? IgnoreCondition { get; set; }

    public bool KeepsNull { get; set; }

    public bool KeepsEmpty { get; set; }

    public int? ScalarStyle { get; set; }

    public int? CollectionStyle { get; set; }

    /// <summary>
    /// Gets the class from <c>[YamlConverter]</c> on the member.
    /// </summary>
    public INamedTypeSymbol? Converter { get; set; }

    public SiblingModel? Sibling { get; set; }

    public bool CanRead { get; set; }

    public bool CanSet { get; set; }

    /// <summary>
    /// Gets whether the items can be added to the collection that the object already has.
    /// </summary>
    public bool CanFill => !CanSet && CanRead && Converter is null && CollectionShape.Find(Type) is { CanAdd: true };

    public bool IsInitOnly { get; set; }

    public bool IsRequired { get; set; }

    public bool IsSerialized => CanRead && IgnoreCondition is not SourceGenerator.IgnoreCondition.Always;

    /// <summary>
    /// Gets the local variable that holds the value while the containing object is read.
    /// </summary>
    public string ValueLocal => $"_value_{Name}";

    /// <summary>
    /// Gets the local variable that holds whether the YAML contained a value.
    /// </summary>
    public string IsSetLocal => $"_set_{Name}";

    /// <summary>
    /// Gets the local variable that holds whether the key was read, also if its value was null. Only used with merge
    /// keys.
    /// </summary>
    public string IsSeenLocal => $"_seen_{Name}";

    /// <summary>
    /// Gets the local variable that holds whether the value was read before the discriminator that it depends on.
    /// Only used with merge keys.
    /// </summary>
    public string IsEarlyLocal => $"_early_{Name}";

    /// <summary>
    /// Gets the name for use in an expression, escaped in case it is a keyword.
    /// </summary>
    public string Identifier => $"@{Name}";
}
