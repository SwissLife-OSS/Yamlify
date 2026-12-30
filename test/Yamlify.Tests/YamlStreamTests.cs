using System.Globalization;
using Yamlify.Nodes;

namespace Yamlify.Tests;

public class YamlStreamTests
{
    [Theory]
    [InlineData("port: 80\nname: '80'\nempty:\nquoted: \"null\"\n", "port: 80\nname: '80'\nempty: null\nquoted: \"null\"\n")]
    [InlineData("image: nginx:latest\noffset: -1\nurl: http://x/#a\n", "image: nginx:latest\noffset: -1\nurl: http://x/#a\n")]
    [InlineData("80: a\ntrue: b\n'81': c\n", "80: a\ntrue: b\n'81': c\n")]
    [InlineData("a: [1, '2', {b: c}]\n", "a: [1, '2', {b: c}]\n")]
    [InlineData("text: |\n  a\n  b\n", "text: |\n  a\n  b\n")]
    [InlineData("? a\n: 1\n? b\n: 2\n", "a: 1\nb: 2\n")]
    [InlineData("? [a, b]\n: 1\n", "? [a, b]\n: 1\n")]
    [InlineData("a: !!str 80\nb: !!int 80\nc: !local x\n", "a: !!str 80\nb: 80\nc: !local x\n")]
    public void Save_LoadedDocument_KeepsTypesAndStyles(string yaml, string expected)
    {
        Assert.Equal(expected, YamlStream.Load(yaml).Save());
    }

    [Fact]
    public void Save_LoadedDirectivesAndMarkers_AreKept()
    {
        const string yaml = "%YAML 1.2\n%TAG !e! tag:example.com,2024:\n---\na: !e!x 1\n...\n---\nb\n";

        var stream = YamlStream.Load(yaml);

        Assert.Equal("1.2", stream[0].Version);
        Assert.Equal(new TagDirective("!e!", "tag:example.com,2024:"), Assert.Single(stream[0].TagDirectives));
        Assert.True(stream[0].HasExplicitStart);
        Assert.True(stream[0].HasExplicitEnd);
        Assert.False(stream[1].HasExplicitEnd);

        var reloaded = YamlStream.Load(stream.Save());
        Assert.Equal(2, reloaded.Count);
        Assert.Equal("1.2", reloaded[0].Version);
        Assert.Equal("tag:example.com,2024:x", ((YamlMappingNode)reloaded[0].RootNode!)["a"].Tag);
    }

    [Fact]
    public void Save_DirectivesInLaterDocument_WritesEndMarkerBefore()
    {
        var stream = new YamlStream(
            new YamlDocument("a"),
            new YamlDocument("b") { Version = "1.2" });

        Assert.Equal("a\n...\n%YAML 1.2\n--- b\n", stream.Save());
    }

    [Fact]
    public void Load_ImplicitDocument_HasNoMarkers()
    {
        var document = Assert.Single(YamlStream.Load("a: 1\n"));

        Assert.False(document.HasExplicitStart);
        Assert.False(document.HasExplicitEnd);
    }

    [Fact]
    public void Load_NestedAliases_DoesNotGrowExponentially()
    {
        var yaml = "a0: &a0 [x]\n";
        for (var i = 1; i <= 60; i++)
        {
            yaml += $"a{i}: &a{i} [*a{i - 1}, *a{i - 1}]\n";
        }

        var stream = YamlStream.Load(yaml);

        Assert.Equal(yaml, stream.Save());
        Assert.Equal(yaml, new YamlStream(stream[0].DeepClone()).Save());
    }

    [Fact]
    public void Load_Alias_ReturnsAnchoredNode()
    {
        var root = LoadMapping("a: &x {b: 1}\nc: *x\nd: &x 2\ne: *x\n");

        Assert.Same(root["a"], root["c"]);
        Assert.Equal("x", root["a"].Anchor);
        Assert.Equal("2", ((YamlScalarNode)root["e"]).Value);
    }

    [Fact]
    public void Load_AliasToContainingNode_StaysAlias()
    {
        const string yaml = "&x\nself: *x\n";

        Assert.IsType<YamlAliasNode>(LoadMapping(yaml)["self"]);
        Assert.IsType<YamlAliasNode>(LoadMapping(YamlStream.Load(yaml).Save())["self"]);
    }

    [Fact]
    public void Save_SharedNodeWithoutName_GetsUnusedAnchor()
    {
        var shared = new YamlSequenceNode("x");
        var root = new YamlMappingNode
        {
            { "a", shared },
            { "b", shared },
            { "c", new YamlScalarNode("y") { Anchor = "anchor1" } },
            { "d", YamlScalarNode.Null },
            { "e", YamlScalarNode.Null }
        };

        Assert.Equal(
            "a: &anchor2\n  - x\nb: *anchor2\nc: &anchor1 y\nd: null\ne: null\n",
            new YamlStream(new YamlDocument(root)).Save());
    }

    [Fact]
    public void Save_NodeContainingItself_WritesAlias()
    {
        var root = new YamlSequenceNode();
        root.Add(root);

        Assert.Equal("&anchor1\n- *anchor1\n", new YamlStream(new YamlDocument(root)).Save());
    }

    [Fact]
    public void Save_CreatedNodes_KeepTheirType()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            var root = new YamlMappingNode
            {
                { "string", "80" },
                { "integer", 80 },
                { "double", 1.5 },
                { "infinity", double.NegativeInfinity },
                { "boolean", true },
                { "static", YamlScalarNode.False },
                { "null", YamlScalarNode.Null },
                { "empty", "" }
            };

            Assert.Equal(
                "string: '80'\ninteger: 80\ndouble: 1.5\ninfinity: -.inf\nboolean: true\nstatic: false\n'null': null\nempty: ''\n",
                new YamlStream(new YamlDocument(root)).Save());
            Assert.Equal(1.5, ((YamlScalarNode)root["double"]).GetDouble());
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void Load_DuplicateKeys_LastValueWins()
    {
        var root = LoadMapping("a: 1\nb: 2\na: 3\n<<: {c: 1}\n<<: {d: 1}\n");

        Assert.Equal(4, root.Count);
        Assert.Equal("3", ((YamlScalarNode)root["a"]).Value);
    }

    [Theory]
    [InlineData("null", true)]
    [InlineData("~", true)]
    [InlineData("", true)]
    [InlineData("'null'", false)]
    [InlineData("''", false)]
    [InlineData("!!str null", false)]
    [InlineData("!!null null", true)]
    public void IsNull_DependsOnStyleAndTag(string value, bool expected)
    {
        Assert.Equal(expected, ((YamlScalarNode)LoadMapping($"a: {value}\n")["a"]).IsNull);
    }

    [Fact]
    public void Load_MoreThan64Levels_ThrowsInsteadOfOverflowing()
    {
        var exception = Assert.Throws<MaxRecursionDepthExceededException>(() => YamlStream.Load(new string('[', 100_000)));

        Assert.Contains("64", exception.Message);
    }

    [Fact]
    public void Load_60Levels_RoundTrips()
    {
        var yaml = new string('[', 60) + "x" + new string(']', 60) + "\n";

        Assert.Equal(yaml, YamlStream.Load(yaml).Save());
    }

    [Theory]
    [InlineData("a: >\n  höhe\n  日本\n\n  😀\n", "höhe 日本\n😀\n")]
    [InlineData("a: \"h\\u00f6he \\U0001F600\n  日本\"\n", "höhe 😀 日本")]
    public void Load_NonAsciiText_IsFoldedAndUnescaped(string yaml, string expected)
    {
        Assert.Equal(expected, ((YamlScalarNode)LoadMapping(yaml)["a"]).Value);
    }

    private static YamlMappingNode LoadMapping(string yaml) => (YamlMappingNode)YamlStream.Load(yaml)[0].RootNode!;
}
