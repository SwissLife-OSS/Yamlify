using Yamlify.Serialization;

namespace Yamlify.Tests.Serialization;

public class FormattedModel
{
    public string? ImageName { get; set; }
    public string? Empty { get; set; }

    [KeepEmptyValue]
    public string? KeptEmpty { get; set; }

    public double Ratio { get; set; }
    public List<string> Commands { get; set; } = [];

    [KeepEmptyValue]
    public List<string> KeptCommands { get; set; } = [];

    [YamlScalarStyle(ScalarStyle.SingleQuoted)]
    [YamlCollectionStyle(CollectionStyle.Flow)]
    public string[]? Arguments { get; set; }

    [YamlScalarStyle(ScalarStyle.Plain)]
    public string? Number { get; set; }

    public string ReadOnly => "computed";

    public int Field = 7;
}

public class NamedModel
{
    public string? FirstName { get; set; }

    [YamlPropertyName("explicit_name")]
    public string? Other { get; set; }
}

[YamlSerializable<FormattedModel>]
[YamlSourceGenerationOptions(
    PropertyNamingPolicy = YamlKnownNamingPolicy.CamelCase,
    DefaultScalarStyle = ScalarStyle.DoubleQuoted,
    IndentSize = 4,
    IndentSequenceItems = true,
    IgnoreNullValues = true,
    IgnoreEmptyStrings = true,
    IgnoreEmptyCollections = true,
    IgnoreReadOnlyProperties = true,
    IncludeFields = true,
    AlwaysWriteDecimalPoint = true,
    NewLine = "\r\n")]
public partial class FormattedContext : YamlSerializerContext;

[YamlSerializable<NamedModel>]
[YamlSourceGenerationOptions(PropertyNamingPolicy = YamlKnownNamingPolicy.SnakeCase)]
public partial class SnakeCaseContext : YamlSerializerContext;

/// <summary>
/// Tests that the values of <see cref="YamlSourceGenerationOptionsAttribute"/> and the formatting attributes on
/// members apply.
/// </summary>
public class SourceGenerationOptionsTests
{
    [Fact]
    public void Serialize_AppliesAllOptionsOfTheContext()
    {
        var model = new FormattedModel
        {
            ImageName = "nginx",
            Empty = "",
            KeptEmpty = "",
            Ratio = 2,
            Commands = ["run", "3"],
            Arguments = ["a", "b"],
            Number = "8080"
        };

        var yaml = YamlSerializer.Serialize(model, FormattedContext.Default.FormattedModel);

        Assert.Equal(
            """
            imageName: "nginx"
            keptEmpty: ""
            ratio: 2.0
            commands:
                - "run"
                - "3"
            keptCommands: []
            arguments: ['a', 'b']
            number: '8080'
            field: 7
            """.ReplaceLineEndings("\r\n"),
            yaml.TrimEnd());
    }

    [Fact]
    public void Serialize_EmptyCollection_IsOmitted()
    {
        var yaml = YamlSerializer.Serialize(new FormattedModel(), FormattedContext.Default.FormattedModel);

        Assert.Equal("ratio: 0.0\r\nkeptCommands: []\r\nfield: 7", yaml.TrimEnd());
    }

    [Theory]
    [InlineData("first_name: Ada\nexplicit_name: x")]
    [InlineData("firstName: Ada\nexplicit_name: x")]
    [InlineData("FirstName: Ada\nOther: x")]
    [InlineData("first-name: Ada\nother: x")]
    public void Deserialize_AcceptsTheNamesOfAllNamingPolicies(string yaml)
    {
        var model = YamlSerializer.Deserialize(yaml, SnakeCaseContext.Default.NamedModel)!;

        Assert.Equal("Ada", model.FirstName);
        Assert.Equal("x", model.Other);
    }

    [Fact]
    public void Serialize_NamingPolicyOfTheCaller_ReplacesThatOfTheContext()
    {
        var options = new YamlSerializerOptions { PropertyNamingPolicy = YamlNamingPolicy.KebabCase };

        var yaml = YamlSerializer.Serialize(
            new NamedModel { FirstName = "Ada", Other = "x" },
            SnakeCaseContext.Default.NamedModel,
            options);

        Assert.Equal("first-name: Ada\nexplicit_name: x", yaml.TrimEnd());
    }

    [Fact]
    public void Serialize_WithScalarStyleSelector_AsksItForEveryString()
    {
        var options = new YamlSerializerOptions
        {
            DefaultScalarStyle = ScalarStyle.DoubleQuoted,
            ScalarStyleSelector = value => value.StartsWith("{{") ? ScalarStyle.Plain : ScalarStyle.Any
        };

        var yaml = YamlSerializer.Serialize(
            new NamedModel { FirstName = "{{ .Values.name }}", Other = "x" },
            SnakeCaseContext.Default.NamedModel,
            options);

        Assert.Contains("explicit_name: \"x\"", yaml);
        Assert.Contains(".Values.name", yaml);
    }
}
