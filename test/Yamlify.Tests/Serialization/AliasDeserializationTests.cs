using System.Text;
using Yamlify.Serialization;

namespace Yamlify.Tests.Serialization;

public class AliasItem
{
    public string? Name { get; set; }
    public int Port { get; set; }
    public List<string> Tags { get; set; } = [];
}

public class AliasModel
{
    public AliasItem? First { get; set; }
    public AliasItem? Second { get; set; }
    public List<AliasItem> Items { get; set; } = [];
    public Dictionary<string, string> Map { get; set; } = [];
    public List<List<string>> Matrix { get; set; } = [];
    public List<Shape> Shapes { get; set; } = [];
    public List<UpperCaseText> Texts { get; set; } = [];
    public YamlValue? Free { get; set; }
}

[YamlConverter(typeof(UpperCaseTextConverter))]
public record UpperCaseText(string? Value);

public class UpperCaseTextConverter : YamlConverter<UpperCaseText>
{
    public override UpperCaseText Read(ref Utf8YamlReader reader, YamlSerializerOptions options)
    {
        var text = reader.GetString();
        reader.Read();
        return new UpperCaseText(text?.ToUpperInvariant());
    }

    public override void Write(Utf8YamlWriter writer, UpperCaseText value, YamlSerializerOptions options) =>
        writer.WriteString(value.Value);
}

[YamlSerializable<AliasModel>]
[YamlSerializable<AliasItem>]
[YamlSerializable<UpperCaseText>]
[YamlSerializable<Shape>]
[YamlDerivedTypeMapping<Shape, Circle>("circle")]
[YamlDerivedTypeMapping<Shape, Rectangle>("rectangle")]
public partial class AliasContext : YamlSerializerContext;

/// <summary>
/// Tests that aliases are read like the nodes they refer to.
/// </summary>
public class AliasDeserializationTests
{
    [Theory]
    [InlineData("first: &a {name: x, port: 1}\nsecond: *a\n")]
    [InlineData("first: &a\n  name: x\n  port: 1\nsecond: *a\n")]
    [InlineData("first: {name: &n x, port: &p 1}\nsecond: {name: *n, port: *p}\n")]
    [InlineData("first:\n  &key name: x\n  port: 1\nsecond:\n  *key : x\n  port: 1\n")]
    [InlineData("unknown: &a\n  name: x\n  port: 1\nfirst: *a\nsecond: *a\n")]
    [InlineData("free: &a\n  name: x\n  port: 1\nfirst: *a\nsecond: *a\n")]
    [InlineData("first: &a !!map\n  name: x\n  port: 1\nsecond: *a\n")]
    [InlineData("first: &a # comment\n  name: x\n  port: 1\nsecond: *a # comment\n")]
    public void Deserialize_Alias_ReadsTheAnchoredNodeAgain(string yaml)
    {
        var result = Deserialize(yaml);

        Assert.Equal("x", result.First!.Name);
        Assert.Equal(1, result.First.Port);
        Assert.Equal("x", result.Second!.Name);
        Assert.Equal(1, result.Second.Port);
        Assert.NotSame(result.First, result.Second);
    }

    [Fact]
    public void Deserialize_AliasesInCollections_ContinueAfterEachAlias()
    {
        var result = Deserialize(
            """
            items:
            - &item
              name: a
              tags: &tags [t, u]
            - *item
            - name: b
              tags: *tags
            - *item
            map: {&k a: &text "one\ntwo", b: *text, c: *k}
            matrix: [&row [x, y], *row, [z], *row]
            """);

        Assert.Equal(["a", "a", "b", "a"], result.Items.Select(item => item.Name));
        Assert.All(result.Items, item => Assert.Equal(["t", "u"], item.Tags));
        Assert.Equal(new Dictionary<string, string> { ["a"] = "one\ntwo", ["b"] = "one\ntwo", ["c"] = "a" }, result.Map);
        Assert.Equal([["x", "y"], ["x", "y"], ["z"], ["x", "y"]], result.Matrix);
    }

    [Fact]
    public void Deserialize_BlockScalarAndEmptyNodes_AreRepeated()
    {
        var result = Deserialize("map:\n  a: &a |\n    one\n    two\n  b: *a\n  c: &c\n  d: *c\n  e: end\n");

        Assert.Equal("one\ntwo\n", result.Map["b"]);
        Assert.Null(result.Map["d"]);
        Assert.Equal("end", result.Map["e"]);
    }

    [Fact]
    public void Deserialize_RedefinedAnchor_UsesTheLastOneBeforeEachAlias()
    {
        var result = Deserialize(
            """
            matrix:
            - &a [first]
            - &b [&s one, *s]
            - *a
            - &a [second]
            - *a
            - [&s two, *s]
            - *b
            """);

        Assert.Equal(
            [["first"], ["one", "one"], ["first"], ["second"], ["second"], ["two", "two"], ["one", "one"]],
            result.Matrix);
    }

    [Fact]
    public void Deserialize_AliasInRepeatedNode_KeepsItsOriginalMeaning()
    {
        var result = Deserialize("map: {a: &x old}\nmatrix:\n- &row [*x]\n- [&x new]\n- *row\n- [*x]\n");

        Assert.Equal([["old"], ["new"], ["old"], ["new"]], result.Matrix);
    }

    [Fact]
    public void Deserialize_AliasesWithCustomConverter_AreReadOneByOne()
    {
        var result = Deserialize("texts: [&a x, *a, *a, y]\n");

        Assert.Equal(["X", "X", "X", "Y"], result.Texts.Select(text => text.Value));
    }

    [Fact]
    public void Deserialize_AliasOfPolymorphicObject_FindsTheDerivedType()
    {
        var result = Deserialize("shapes:\n- &s\n  size: 3\n  $type: &t circle\n- *s\n- {size: [1], $type: rectangle}\n- {$type: *t, size: 4}\n");

        Assert.Equal([3, 3, 4], result.Shapes.OfType<Circle>().Select(circle => circle.Size));
        Assert.IsType<Rectangle>(result.Shapes[2]);
    }

    [Fact]
    public void Deserialize_AliasInFreeFormContent_IsResolved()
    {
        var result = Deserialize("first: &a {name: x}\nfree:\n  copy: *a\n  list: [*a]\n");

        Assert.True(result.Free!.TryGetValue("copy", out var copy));
        Assert.True(result.Free.TryGetValue("list", out var list));
        Assert.Equal(YamlValue.Mapping([new("name", "x")]), copy);
        Assert.Equal(YamlValue.Sequence([copy]), list);
    }

    [Theory]
    [InlineData("first: *missing\n", "does not refer to an earlier node", 1)]
    [InlineData("unknown: [*missing]\n", "does not refer to an earlier node", 1)]
    [InlineData("first: *a\nsecond: &a {name: x}\n", "does not refer to an earlier node", 1)]
    [InlineData("free: &a\n  self: *a\n", "refers to a node that contains it", 2)]
    [InlineData("unknown: &a [x, &b [*a]]\n", "refers to a node that contains it", 1)]
    public void Deserialize_AliasWithoutUsableNode_Throws(string yaml, string message, int line)
    {
        var exception = Assert.Throws<YamlException>(() => Deserialize(yaml));

        Assert.Contains(message, exception.Message);
        Assert.Equal(line, exception.Position!.Value.Line);
    }

    [Theory]
    [InlineData("free")]
    [InlineData("unknown")]
    public void Deserialize_ExponentialAliases_ThrowsInsteadOfExpandingThem(string name)
    {
        var yaml = new StringBuilder($"{name}:\n- &a0 [x]\n");
        for (var i = 1; i < 40; i++)
        {
            yaml.Append($"- &a{i} [*a{i - 1}, *a{i - 1}, *a{i - 1}]\n");
        }

        var exception = Assert.Throws<YamlException>(() => Deserialize(yaml.ToString()));

        Assert.Contains("repeat more than", exception.Message);
    }

    [Fact]
    public void Deserialize_NestedAliases_CountTowardsMaxDepth()
    {
        var options = new YamlSerializerOptions { MaxDepth = 4, TypeInfoResolver = AliasContext.Default };

        Assert.Throws<MaxRecursionDepthExceededException>(
            () => YamlSerializer.Deserialize<AliasModel>("unknown: [&a [x], &b [*a], &c [*b]]\nfree: [[*c]]\n", options));
    }

    private static AliasModel Deserialize(string yaml) =>
        YamlSerializer.Deserialize(yaml, AliasContext.Default.AliasModel)!;
}
