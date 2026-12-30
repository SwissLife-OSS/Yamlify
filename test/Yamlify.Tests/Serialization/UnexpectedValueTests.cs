using Yamlify.Serialization;

namespace Yamlify.Tests.Serialization;

public class StrictModel
{
    public string? Text { get; set; }
    public int Number { get; set; }
    public byte Small { get; set; }
    public double Ratio { get; set; }
    public bool Flag { get; set; }
    public bool? OptionalFlag { get; set; }
    public DayOfWeek Day { get; set; }
    public DateOnly Date { get; set; }
    public Uri? Link { get; set; }
    public AliasItem? Item { get; set; }
    public List<AliasItem> Users { get; set; } = [];
    public int[] Numbers { get; set; } = [];
    public Dictionary<string, string> Labels { get; set; } = [];
    public Dictionary<int, string> Names { get; set; } = [];
}

public class ModelWithMergeKeyMember
{
    [YamlPropertyName("<<")]
    public string? Merge { get; set; }
}

[YamlSerializable<StrictModel>]
[YamlSerializable<AliasItem>]
[YamlSerializable<ModelWithMergeKeyMember>]
[YamlSerializable<Shape>]
[YamlDerivedTypeMapping<Shape, Circle>("circle")]
public partial class StrictContext : YamlSerializerContext;

/// <summary>
/// Tests that a value that does not fit its type is an error instead of a silent default.
/// </summary>
public class UnexpectedValueTests
{
    [Theory]
    [InlineData("users: 3", "The value is not a sequence.")]
    [InlineData("users: {a: b}", "Expected a sequence, but found a mapping.")]
    [InlineData("users: [text]", "The value is not a mapping.")]
    [InlineData("item: [a]", "Expected a mapping, but found a sequence.")]
    [InlineData("item: ''", "The value is not a mapping.")]
    [InlineData("labels: [a]", "Expected a mapping, but found a sequence.")]
    [InlineData("labels: {a: [b]}", "Expected a string, but found a sequence.")]
    [InlineData("labels: {[a]: b}", "Expected a string, but found a sequence.")]
    [InlineData("names: {one: b}", "The value is not an integer in the range of 'int'.")]
    [InlineData("text: {a: b}", "Expected a string, but found a mapping.")]
    [InlineData("number: abc", "The value is not an integer in the range of 'int'.")]
    [InlineData("number: 1.5", "The value is not an integer in the range of 'int'.")]
    [InlineData("number: 3000000000", "The value is not an integer in the range of 'int'.")]
    [InlineData("numbers: [1, x]", "The value is not an integer in the range of 'int'.")]
    [InlineData("small: 256", "The value is not an integer in the range of 'byte'.")]
    [InlineData("ratio: high", "The value is not a number.")]
    [InlineData("flag: maybe", "The value is not a boolean.")]
    [InlineData("optional-flag: maybe", "The value is not a boolean.")]
    [InlineData("day: Someday", "The value is not a value of the enum 'DayOfWeek'.")]
    [InlineData("date: tomorrow", "The value is not a date.")]
    public void Deserialize_ValueThatDoesNotFit_Throws(string yaml, string message)
    {
        var exception = Assert.Throws<YamlException>(() => Deserialize($"unknown: 1\n{yaml}\n"));

        Assert.StartsWith(message, exception.Message);
        Assert.Equal(2, exception.Position!.Value.Line);
    }

    [Fact]
    public void Deserialize_RootOfTheWrongKind_Throws()
    {
        Assert.Throws<YamlException>(() => Deserialize("- a\n"));
        Assert.Throws<YamlException>(() => Deserialize("text\n"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("# comment\n")]
    [InlineData("---\n")]
    [InlineData("null\n")]
    public void Deserialize_EmptyDocument_ReturnsNull(string yaml)
    {
        Assert.Null(YamlSerializer.Deserialize(yaml, StrictContext.Default.StrictModel));
    }

    [Fact]
    public void Deserialize_NullValues_GiveDefaults()
    {
        var result = Deserialize("text:\nnumber:\nflag: null\nday: ~\ndate:\nlink:\nitem:\nusers:\nnumbers: null\nlabels: {a: }\n");

        Assert.Null(result.Text);
        Assert.Equal(0, result.Number);
        Assert.False(result.Flag);
        Assert.Equal(DayOfWeek.Sunday, result.Day);
        Assert.Null(result.Link);
        Assert.Null(result.Item);
        Assert.Empty(result.Users);
        Assert.Empty(result.Numbers);
        Assert.Null(result.Labels["a"]);
    }

    [Fact]
    public void Deserialize_ScalarsOfTheCoreSchema_AreAccepted()
    {
        var result = Deserialize("text: 5\nnumber: 0x1F\nsmall: +5\nratio: 3\nflag: True\nnumbers: [0o17, '7', -1]\nnames: {1: a}\n");

        Assert.Equal("5", result.Text);
        Assert.Equal(31, result.Number);
        Assert.Equal(5, result.Small);
        Assert.Equal(3, result.Ratio);
        Assert.True(result.Flag);
        Assert.Equal([15, 7, -1], result.Numbers);
        Assert.Equal("a", result.Names[1]);
    }

    [Fact]
    public void Deserialize_InvalidScalar_DoesNotRevealTheValue()
    {
        var exception = Assert.Throws<YamlException>(() => Deserialize("number: s3cret\n"));

        Assert.DoesNotContain("s3cret", exception.Message);
    }

    [Theory]
    [InlineData("item: &a {name: x}\nusers:\n- <<: *a\n  port: 1\n", 3)]
    [InlineData("labels: &a {b: c}\nlabels:\n  <<: *a\n", 3)]
    public void Deserialize_MergeKey_Throws(string yaml, int line)
    {
        var exception = Assert.Throws<YamlException>(() => Deserialize(yaml));

        Assert.StartsWith("The merge key '<<' is not supported.", exception.Message);
        Assert.Equal(line, exception.Position!.Value.Line);
    }

    [Fact]
    public void Deserialize_MergeKeyInPolymorphicObject_Throws()
    {
        Assert.Throws<YamlException>(
            () => YamlSerializer.Deserialize("<<: {$type: circle}\nsize: 1\n", StrictContext.Default.Shape));
    }

    [Fact]
    public void KeyNamedLikeTheMergeKey_RoundTrips()
    {
        var yaml = YamlSerializer.Serialize(new StrictModel { Labels = { ["<<"] = "x" } }, StrictContext.Default.StrictModel);
        Assert.Equal("x", Deserialize(yaml).Labels["<<"]);

        yaml = YamlSerializer.Serialize(new ModelWithMergeKeyMember { Merge = "x" }, StrictContext.Default.ModelWithMergeKeyMember);
        Assert.Equal("x", YamlSerializer.Deserialize(yaml, StrictContext.Default.ModelWithMergeKeyMember)!.Merge);
    }

    private static StrictModel Deserialize(string yaml) =>
        YamlSerializer.Deserialize(yaml, StrictContext.Default.StrictModel)!;
}
