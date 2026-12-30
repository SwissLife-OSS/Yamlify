using System.Text;
using Yamlify.Serialization;

namespace Yamlify.Tests.Serialization;

public class MergeItem
{
    public string? Name { get; set; }
    public int Port { get; set; }
    public List<string>? Tags { get; set; }
    public MergeItem? Child { get; set; }
}

public record MergeRecord(string Name, int Port = 5);

public class MergeModel
{
    public MergeItem? Base { get; set; }
    public MergeItem? Item { get; set; }
    public MergeRecord? Record { get; set; }
    public List<MergeItem> Items { get; set; } = [];
    public Dictionary<string, string?> Map { get; set; } = [];
    public Dictionary<int, string> Numbers { get; set; } = [];
    public IReadOnlyDictionary<string, MergeItem>? ItemMap { get; set; }
    public Shape? Shape { get; set; }
    public SimpleVariableContainer? Variable { get; set; }
    public YamlValue? Free { get; set; }
    public string? After { get; set; }
}

[YamlSourceGenerationOptions(AllowMergeKeys = true)]
[YamlSerializable<MergeModel>]
[YamlSerializable<MergeItem>]
[YamlSerializable<MergeRecord>]
[YamlSerializable<SimpleVariableContainer>]
[YamlSerializable<IntegerVariableValue>]
[YamlSerializable<StringVariableValue>]
[YamlSerializable<BooleanVariableValue>]
[YamlSerializable<Shape>]
[YamlDerivedTypeMapping<Shape, Circle>("circle")]
[YamlDerivedTypeMapping<Shape, Rectangle>("rectangle")]
public partial class MergeContext : YamlSerializerContext;

/// <summary>
/// Tests that merge keys are resolved if the context allows them. Each result is compared with that of the same YAML
/// with the merged entries written out.
/// </summary>
public class MergeKeyDeserializationTests
{
    private const string Bases = "a: &a {name: a, port: 1}\nb: &b {name: b, tags: [b]}\n";

    [Theory]
    [InlineData("item: {<<: *a}", "item: {name: a, port: 1}")]
    [InlineData("item: {name: x, <<: *a}", "item: {name: x, port: 1}")]
    [InlineData("item: {<<: *a, name: x}", "item: {name: x, port: 1}")]
    [InlineData("item:\n  <<: *a\n  name: x", "item: {name: x, port: 1}")]
    [InlineData("item:\n  name: x\n  <<: *a", "item: {name: x, port: 1}")]
    [InlineData("item: {name: null, <<: *a}", "item: {name: null, port: 1}")]
    [InlineData("item: {<<: [*a, *b]}", "item: {name: a, port: 1, tags: [b]}")]
    [InlineData("item: {<<: [*b, *a]}", "item: {name: b, port: 1, tags: [b]}")]
    [InlineData("item:\n  <<:\n    - *b\n    - *a\n  port: 7", "item: {name: b, port: 7, tags: [b]}")]
    [InlineData("item:\n  <<:\n  - *b\n  - *a", "item: {name: b, port: 1, tags: [b]}")]
    [InlineData("item: {<<: *a, <<: *b}", "item: {name: b, port: 1, tags: [b]}")]
    [InlineData("item: {<<: []}", "item: {}")]
    [InlineData("item: {<<: {}}", "item: {}")]
    [InlineData("item: {<<: {name: x, port: 2}}", "item: {name: x, port: 2}")]
    [InlineData("item:\n  <<:\n    name: x\n    port: 2\n  name: y", "item: {name: y, port: 2}")]
    [InlineData("item: {<<: [{name: x}, *a]}", "item: {name: x, port: 1}")]
    [InlineData("list: &l [*b, *a]\nitem: {<<: *l}", "item: {name: b, port: 1, tags: [b]}")]
    [InlineData("item: {!!merge <<: *a}", "item: {name: a, port: 1}")]
    [InlineData("item: {&k <<: *a}\nbase: {*k : *b}", "item: {name: a, port: 1}\nbase: {name: b, tags: [b]}")]
    [InlineData("item: {<<: *a, unknown: {<<: 1}}", "item: {name: a, port: 1}")]
    public void Deserialize_Object_MergesTheEntries(string yaml, string expected) => AssertSame(yaml, expected);

    [Theory]
    [InlineData("c: &c {<<: *a, name: c}\nitem: {<<: *c}", "item: {name: c, port: 1}")]
    [InlineData("c: &c {<<: *a, name: c}\nitem: {<<: *c, port: 3}", "item: {name: c, port: 3}")]
    [InlineData("c: &c {<<: *a}\nd: &d {<<: *c}\ne: &e {<<: [*d, *b]}\nitem: {<<: *e}", "item: {name: a, port: 1, tags: [b]}")]
    [InlineData("item: {<<: {<<: {<<: *a, name: x}, tags: [t]}}", "item: {name: x, port: 1, tags: [t]}")]
    [InlineData("item: {<<: [{<<: *a}, {<<: *b}]}", "item: {name: a, port: 1, tags: [b]}")]
    [InlineData("item: {child: {<<: *a}, <<: *b}", "item: {child: {name: a, port: 1}, name: b, tags: [b]}")]
    [InlineData("item: {<<: {child: {<<: *a, port: 4}, name: y}}", "item: {child: {name: a, port: 4}, name: y}")]
    [InlineData("item: {child: {name: x}, <<: {child: {port: 9}}}", "item: {child: {name: x}}")]
    [InlineData("items: [{<<: *a}, {<<: *b}, {name: x}]", "items: [{name: a, port: 1}, {name: b, tags: [b]}, {name: x}]")]
    [InlineData("items:\n- <<: *a\n  port: 2\n- *a\n- <<: *b", "items: [{name: a, port: 2}, {name: a, port: 1}, {name: b, tags: [b]}]")]
    [InlineData("base: &c {<<: *a, name: c}\nitem: *c\nitems: [*c, *c]", "base: {name: c, port: 1}\nitem: {name: c, port: 1}\nitems: [{name: c, port: 1}, {name: c, port: 1}]")]
    public void Deserialize_NestedMerges_AreResolvedInside(string yaml, string expected) => AssertSame(yaml, expected);

    [Theory]
    [InlineData("map: {<<: *a, port: 2, x: y}", "map: {port: 2, x: y, name: a}")]
    [InlineData("map: {<<: [*a, {name: z, q: r}]}", "map: {name: a, port: 1, q: r}")]
    [InlineData("map: {name: null, <<: *a}", "map: {name: null, port: 1}")]
    [InlineData("numbers: {1: x, <<: {1: y, 2: z}}", "numbers: {1: x, 2: z}")]
    [InlineData("itemMap: {p: {<<: *a}, <<: {p: *b, q: *b}}", "itemMap: {p: {name: a, port: 1}, q: {name: b, tags: [b]}}")]
    [InlineData("free: {x: 1, <<: [*a, {name: z, l: [{<<: *b}]}]}", "free: {x: 1, name: a, port: 1, l: [{name: b, tags: [b]}]}")]
    [InlineData("record: {<<: *a}", "record: {name: a, port: 1}")]
    [InlineData("record: {<<: {name: x}}", "record: {name: x}")]
    [InlineData("shape: {<<: {$type: circle, size: 2}, name: red}", "shape: {$type: circle, size: 2, name: red}")]
    [InlineData("shape: {$type: circle, <<: {$type: rectangle, size: 2, name: c}}", "shape: {$type: circle, size: 2, name: c}")]
    [InlineData("variable: {type: Integer, <<: {value: {value: 3}}}", "variable: {type: Integer, value: {value: 3}}")]
    [InlineData("variable: {<<: {type: Integer, value: {value: 3}}, name: x}", "variable: {name: x, type: Integer, value: {value: 3}}")]
    public void Deserialize_OtherTypes_MergesTheEntries(string yaml, string expected) => AssertSame(yaml, expected);

    [Theory]
    [InlineData("\"<<\"")]
    [InlineData("'<<'")]
    [InlineData("!!str <<")]
    public void Deserialize_QuotedMergeKey_IsAnOrdinaryKey(string key)
    {
        var result = Deserialize($"map: {{{key}: x}}\nfree: {{{key}: x}}\n");

        Assert.Equal("x", result.Map["<<"]);
        Assert.Equal("x", Assert.Single(result.Free!.Properties, property => property.Key == "<<").Value.GetString());
    }

    [Theory]
    [InlineData("item: {<<: &x {name: x}, child: *x}")]
    [InlineData("item: {<<: {child: &x {name: x}, name: x}}\nbase: *x")]
    [InlineData("item: {<<: [&x {name: x}], child: *x}")]
    public void Deserialize_AnchorInMergedValue_CanBeUsedAfterwards(string yaml)
    {
        var result = Deserialize(yaml);

        Assert.Equal("x", result.Item!.Name);
        Assert.Equal("x", (result.Base ?? result.Item.Child)!.Name);
    }

    [Fact]
    public void Deserialize_AnchorDefinedAgain_MergesTheNodeBeforeTheKey()
    {
        var result = Deserialize("a: &x {name: old}\nitem: {<<: *x, child: &x {name: new}}\nbase: {<<: *x}");

        Assert.Equal("old", result.Item!.Name);
        Assert.Equal("new", result.Base!.Name);
    }

    [Theory]
    [InlineData("item: {<<: 1}")]
    [InlineData("item: {<<: }")]
    [InlineData("item: {<<: null}")]
    [InlineData("item: {<<: [1]}")]
    [InlineData("item: {<<: [[{name: x}]]}")]
    [InlineData("n: &n 1\nitem: {<<: *n}")]
    [InlineData("map: {<<: x}")]
    [InlineData("free: {<<: x}")]
    public void Deserialize_MergeOfOtherValue_Throws(string yaml)
    {
        var exception = Assert.Throws<YamlException>(() => Deserialize(yaml));

        Assert.Contains("has to be a mapping or a sequence of mappings", exception.Message);
        Assert.NotNull(exception.Position);
    }

    [Theory]
    [InlineData("item: &x {<<: *x}")]
    [InlineData("item: &x {name: a, <<: [*x]}")]
    [InlineData("item: {<<: &x {<<: *x}}")]
    [InlineData("free: &x {<<: *x}")]
    [InlineData("item: {<<: *missing}")]
    public void Deserialize_MergeOfItselfOrMissingAnchor_Throws(string yaml) =>
        Assert.Throws<YamlException>(() => Deserialize(yaml));

    [Fact]
    public void Deserialize_ExponentialMerges_Throws()
    {
        var yaml = new StringBuilder("k0: &k0 {x: ").Append('y', 1000).Append("}\n");
        for (var i = 1; i < 40; i++)
        {
            yaml.Append($"k{i}: &k{i} {{<<: [*k{i - 1}, *k{i - 1}]}}\n");
        }

        yaml.Append("map: {<<: *k39}\n");

        Assert.Throws<YamlException>(() => Deserialize(yaml.ToString()));
    }

    [Fact]
    public void Deserialize_DiscriminatorMergedAfterOwnValue_Throws()
    {
        var exception = Assert.Throws<YamlException>(
            () => Deserialize("variable: {value: {value: 3}, <<: {type: Integer}}"));

        Assert.Contains("depends on", exception.Message);
    }

    [Fact]
    public void Deserialize_ConverterByHand_CanResolveMergeKeys()
    {
        var reader = new Utf8YamlReader("{x: 1, <<: {x: 2, y: 3}}"u8);
        reader.Read();
        while (reader.TokenType != YamlTokenType.MappingStart)
        {
            reader.Read();
        }

        var value = YamlValue.Read(ref reader, allowMergeKeys: true);

        Assert.Equal(YamlValue.Mapping(new("x", 1), new("y", 3)), value);
        Assert.Equal(YamlTokenType.DocumentEnd, reader.TokenType);
    }

    private static void AssertSame(string yaml, string expected)
    {
        var actual = Deserialize($"{Bases}{yaml}\nafter: end\n");

        Assert.Equal("end", actual.After);
        Assert.Equal(Serialize(Deserialize($"{expected}\nafter: end\n")), Serialize(actual));
    }

    private static MergeModel Deserialize(string yaml) =>
        YamlSerializer.Deserialize(yaml, MergeContext.Default.MergeModel)!;

    private static string Serialize(MergeModel value) =>
        YamlSerializer.Serialize(value, MergeContext.Default.MergeModel);
}
