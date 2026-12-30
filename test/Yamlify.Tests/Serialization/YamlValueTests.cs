using Yamlify.Serialization;

namespace Yamlify.Tests.Serialization;

public class ModelWithFreeFormContent
{
    public string? Kind { get; set; }
    public YamlValue? Spec { get; set; }
    public Dictionary<string, YamlValue> Values { get; set; } = [];
}

[YamlSerializable<ModelWithFreeFormContent>]
[YamlSourceGenerationOptions(IgnoreNullValues = true, IgnoreEmptyCollections = true)]
public partial class FreeFormContext : YamlSerializerContext;

public class YamlValueTests
{
    [Fact]
    public void FreeFormContent_RoundTripsWithItsTypes()
    {
        var model = new ModelWithFreeFormContent
        {
            Kind = "Custom",
            Spec = YamlValue.Mapping(
                new("replicas", 3),
                new("ratio", 0.5),
                new("enabled", true),
                new("version", "1.0"),
                new("none", YamlValue.Null),
                new("ports", YamlValue.Sequence(80, "443")))
        };

        var yaml = YamlSerializer.Serialize(model, FreeFormContext.Default.ModelWithFreeFormContent);
        var result = YamlSerializer.Deserialize(yaml, FreeFormContext.Default.ModelWithFreeFormContent)!;

        Assert.Equal(model.Spec, result.Spec);
        Assert.DoesNotContain("values", yaml);
        Assert.Equal(YamlValueKind.String, result.Spec!.Properties[3].Value.Kind);
    }

    [Theory]
    [InlineData("null", YamlValueKind.Null)]
    [InlineData("true", YamlValueKind.Boolean)]
    [InlineData("0x1F", YamlValueKind.Integer)]
    [InlineData("1e3", YamlValueKind.Float)]
    [InlineData("'12'", YamlValueKind.String)]
    [InlineData("yes", YamlValueKind.String)]
    public void Read_ResolvesPlainScalarsWithTheCoreSchema(string yaml, YamlValueKind expected)
    {
        var model = YamlSerializer.Deserialize($"values:\n  a: {yaml}", FreeFormContext.Default.ModelWithFreeFormContent)!;

        Assert.Equal(expected, model.Values["a"].Kind);
    }

    [Fact]
    public void Get_ValueOfAnotherKind_Throws()
    {
        YamlValue value = "text";

        Assert.Throws<InvalidOperationException>(() => value.GetInt64());
        Assert.Throws<InvalidOperationException>(() => value.Items);
    }

    [Fact]
    public void Mapping_WithDuplicateKeys_Throws()
    {
        Assert.Throws<ArgumentException>(() => YamlValue.Mapping(new("a", 1), new("a", 2)));
    }

    [Fact]
    public void Equals_ComparesContent()
    {
        var first = YamlValue.Mapping(new KeyValuePair<string, YamlValue>("a", YamlValue.Sequence(1, 2)));
        var second = YamlValue.Mapping(new KeyValuePair<string, YamlValue>("a", YamlValue.Sequence(1, 2)));

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, YamlValue.Mapping(new KeyValuePair<string, YamlValue>("a", YamlValue.Sequence(1))));
    }
}
