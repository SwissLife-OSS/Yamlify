using Yamlify.Serialization;

namespace Yamlify.Tests.Serialization;

/// <summary>
/// Tests that YAML features beyond plain mappings and sequences neither hang nor corrupt typed deserialization.
/// </summary>
public class DocumentFeatureDeserializationTests
{
    [Theory]
    [InlineData("? name\n: Test\n? value\n: 42\n")]
    [InlineData("&a name: &b Test\nvalue: 42\n")]
    [InlineData("!!str name: !!str Test\nvalue: !!int 42\n")]
    [InlineData("%YAML 1.2\n---\nname: Test\nvalue: 42\n...\n")]
    [InlineData("# comment\nname: Test # comment\n\n# comment\nvalue: 42\n")]
    [InlineData("{name: Test, value: 42}")]
    [InlineData("? [a, b]\n: unknown\nname: Test\nvalue: 42\n")]
    [InlineData("? {a: b}\n: {c: [d]}\nname: Test\nvalue: 42\n")]
    [InlineData("\uFEFFname: Test\r\nvalue: 42\r\n")]
    public void Deserialize_EquivalentDocuments_GiveTheSameObject(string yaml)
    {
        var result = YamlSerializer.Deserialize(yaml, TestSerializerContext.Default.SimpleClass)!;

        Assert.Equal("Test", result.Name);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Deserialize_DeeperThanMaxDepth_Throws()
    {
        var yaml = $"unknown: {new string('[', 100_000)}";

        Assert.Throws<MaxRecursionDepthExceededException>(
            () => YamlSerializer.Deserialize(yaml, TestSerializerContext.Default.SimpleClass));
    }

    [Fact]
    public void Deserialize_WithMaxDepthOfTheCaller_AppliesIt()
    {
        var options = new YamlSerializerOptions { MaxDepth = 2, TypeInfoResolver = TestSerializerContext.Default };

        Assert.NotNull(YamlSerializer.Deserialize<SimpleClass>("unknown: [a]", options));
        Assert.Throws<MaxRecursionDepthExceededException>(
            () => YamlSerializer.Deserialize<SimpleClass>("unknown: [[a]]", options));
    }
}
