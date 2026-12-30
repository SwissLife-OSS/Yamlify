using System.Buffers;
using System.Text;

namespace Yamlify.Tests;

public class Utf8YamlWriterTests
{
    private static string Write(Action<Utf8YamlWriter> write, YamlWriterOptions? options = null)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8YamlWriter(buffer, options))
        {
            write(writer);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static List<(string? Value, ScalarStyle Style)> ReadScalars(string yaml)
    {
        var scalars = new List<(string?, ScalarStyle)>();
        var reader = new Utf8YamlReader(Encoding.UTF8.GetBytes(yaml));
        while (reader.Read())
        {
            if (reader.TokenType == YamlTokenType.Scalar)
            {
                scalars.Add((reader.GetString(), reader.ScalarStyle));
            }
        }

        return scalars;
    }

    private static void WriteInAllPositions(Utf8YamlWriter writer, string value, ScalarStyle style)
    {
        writer.WriteMappingStart();
        writer.WritePropertyName(value, style);
        writer.WriteString(value, style);
        writer.WritePropertyName("list");
        writer.WriteSequenceStart();
        writer.WriteString(value, style);
        writer.WriteSequenceStart();
        writer.WriteString(value, style);
        writer.WriteSequenceEnd();
        writer.WriteSequenceEnd();
        writer.WritePropertyName("flow");
        writer.WriteSequenceStart(CollectionStyle.Flow);
        writer.WriteString(value, style);
        writer.WriteMappingStart(CollectionStyle.Flow);
        writer.WritePropertyName(value, style);
        writer.WriteString(value, style);
        writer.WriteMappingEnd();
        writer.WriteSequenceEnd();
        writer.WriteMappingEnd();
    }

    private static void AssertRoundTrips(string value, ScalarStyle style, YamlWriterOptions? options = null)
    {
        var yaml = Write(w => WriteInAllPositions(w, value, style), options);
        var actual = ReadScalars(yaml).Select(s => s.Value);

        Assert.True(
            actual.SequenceEqual([value, value, "list", value, value, "flow", value, value, value]),
            $"Value {Uri.EscapeDataString(value)} in style {style} was not read back from:\n{yaml}");
    }

    [Theory]
    [InlineData("8080")]
    [InlineData("-1")]
    [InlineData("01")]
    [InlineData("1.5")]
    [InlineData("1e3")]
    [InlineData(".5")]
    [InlineData("0x1F")]
    [InlineData("0o17")]
    [InlineData("1_000")]
    [InlineData("-.inf")]
    [InlineData(".NaN")]
    [InlineData("True")]
    [InlineData("null")]
    [InlineData("~")]
    [InlineData("yes")]
    [InlineData("Off")]
    [InlineData("<<")]
    [InlineData("")]
    public void WriteString_ValueThatWouldChangeItsType_IsQuoted(string value)
    {
        var yaml = Write(w => w.WriteString(value));

        Assert.Equal($"'{value}'", yaml);
    }

    [Theory]
    [InlineData("nginx")]
    [InlineData("1.2.3")]
    [InlineData("2024-01-15")]
    [InlineData("e3")]
    [InlineData("0xyz")]
    [InlineData("_")]
    [InlineData("a, b")]
    [InlineData("it's")]
    [InlineData("grüße 🎉")]
    public void WriteString_UnambiguousValue_StaysPlain(string value)
    {
        var yaml = Write(w => w.WriteString(value));

        Assert.Equal(value, yaml);
    }

    [Theory]
    [InlineData(" leading")]
    [InlineData("trailing ")]
    [InlineData("a, b")]
    [InlineData("a: b")]
    [InlineData("a #b")]
    [InlineData("- a")]
    [InlineData("---")]
    [InlineData("...")]
    [InlineData("{a}")]
    [InlineData("a]")]
    [InlineData("tab\there")]
    [InlineData("\tleading tab")]
    [InlineData("it's \"quoted\" \\ here")]
    [InlineData("emoji 🎉 and\u00a0space")]
    [InlineData("a\r\nb")]
    [InlineData("a\u0085b\u2028c\u2029d\uFEFFe")]
    [InlineData("\0\a\b\v\f\u001b\u0001\u007f")]
    [InlineData("a\nb")]
    [InlineData("a\nb\n")]
    [InlineData("a\nb\n\n")]
    [InlineData("  indented\nfirst line\n")]
    [InlineData("\n\n  blank lines first")]
    [InlineData("  \nspaces only first")]
    [InlineData("a\n\n\nb\n  more\n\n  indented\nc")]
    [InlineData("a\n  ")]
    [InlineData("\n")]
    [InlineData(" \n ")]
    [InlineData("# not a comment\n--- not a marker\n")]
    public void WriteString_AnyStyle_ReadsBackUnchanged(string value)
    {
        foreach (var style in Enum.GetValues<ScalarStyle>().Except([ScalarStyle.Verbatim]))
        {
            AssertRoundTrips(value, style);
            AssertRoundTrips(value, style, new YamlWriterOptions { IndentSize = 4, IndentSequenceItems = false });
        }
    }

    [Fact]
    public void WriteString_GeneratedValues_ReadBackUnchanged()
    {
        const string Alphabet = "a1 \n\t:#-?,[]{}&*!|>'\"%@`~\\._🎉\r";
        var runes = Alphabet.EnumerateRunes().ToArray();
        var random = new Random(4711);

        for (var i = 0; i < 5000; i++)
        {
            var value = string.Concat(Enumerable.Range(0, random.Next(1, 9)).Select(_ => runes[random.Next(runes.Length)]));
            var style = (ScalarStyle)random.Next((int)ScalarStyle.Verbatim);

            AssertRoundTrips(value, style);
        }
    }

    [Fact]
    public void WritePropertyName_LongerThanImplicitKeyLimit_ReadsBackUnchanged()
    {
        AssertRoundTrips(new string('k', 3000), ScalarStyle.Any);
        AssertRoundTrips(new string('\u0001', 400), ScalarStyle.Any);
    }

    [Theory]
    [InlineData("  a\nb", "k: |2-\n    a\n  b")]
    [InlineData("a\nb", "k: |-\n  a\n  b")]
    [InlineData("a\nb\n", "k: |\n  a\n  b\n")]
    [InlineData("a\nb\n\n", "k: |+\n  a\n  b\n\n")]
    public void WriteString_MultiLine_UsesLiteralStyle(string value, string expected)
    {
        var yaml = Write(w =>
        {
            w.WriteMappingStart();
            w.WritePropertyName("k");
            w.WriteString(value);
            w.WriteMappingEnd();
        });

        Assert.Equal(expected, yaml);
    }

    [Fact]
    public void Write_NestedCollections_UsesExpectedLayout()
    {
        var yaml = Write(w =>
        {
            w.WriteMappingStart();
            w.WritePropertyName("matrix");
            w.WriteSequenceStart();
            w.WriteSequenceStart();
            w.WriteNumber(1);
            w.WriteNumber(2);
            w.WriteSequenceEnd();
            w.WriteMappingStart();
            w.WritePropertyName("name");
            w.WriteString("a");
            w.WritePropertyName("tags");
            w.WriteSequenceStart();
            w.WriteString("b");
            w.WriteSequenceEnd();
            w.WriteMappingEnd();
            w.WriteSequenceEnd();
            w.WritePropertyName("emptyList");
            w.WriteSequenceStart();
            w.WriteSequenceEnd();
            w.WritePropertyName("emptyMap");
            w.WriteMappingStart();
            w.WriteMappingEnd();
            w.WritePropertyName("flow");
            w.WriteMappingStart(CollectionStyle.Flow);
            w.WritePropertyName("a");
            w.WriteNumber(1);
            w.WritePropertyName("b");
            w.WriteSequenceStart(CollectionStyle.Flow);
            w.WriteString("x");
            w.WriteString("y, z");
            w.WriteSequenceEnd();
            w.WriteMappingEnd();
            w.WriteMappingEnd();
        });

        Assert.Equal(
            """
            matrix:
              - - 1
                - 2
              - name: a
                tags:
                  - b
            emptyList: []
            emptyMap: {}
            flow: {a: 1, b: [x, 'y, z']}
            """.ReplaceLineEndings("\n"),
            yaml);
    }

    [Fact]
    public void WriteTagAndAnchor_PrecedeTheirNode()
    {
        var yaml = Write(w =>
        {
            w.WriteSequenceStart();
            w.WriteTag("tag:yaml.org,2002:str");
            w.WriteAnchor("a");
            w.WriteString("x");
            w.WriteAlias("a");
            w.WriteTag("!local");
            w.WriteMappingStart();
            w.WritePropertyName("k");
            w.WriteTag("tag:example.com,2000:thing");
            w.WriteSequenceStart(CollectionStyle.Flow);
            w.WriteSequenceEnd();
            w.WriteMappingEnd();
            w.WriteSequenceEnd();
        });

        Assert.Equal("- !!str &a x\n- *a\n- !local\n  k: !<tag:example.com,2000:thing> []", yaml);
    }

    [Fact]
    public void Write_CollectionAsKey_UsesExplicitKey()
    {
        var yaml = Write(w =>
        {
            w.WriteMappingStart();
            w.WriteSequenceStart();
            w.WriteString("a");
            w.WriteString("b");
            w.WriteSequenceEnd();
            w.WriteMappingStart();
            w.WritePropertyName("c");
            w.WriteNumber(1);
            w.WriteMappingEnd();
            w.WriteMappingEnd();
        });

        Assert.Equal("? - a\n  - b\n: c: 1", yaml);
    }

    [Fact]
    public void WriteComment_InEveryPosition_DoesNotChangeTheContent()
    {
        var yaml = Write(w =>
        {
            w.WriteComment("head\r\nsecond line");
            w.WriteMappingStart();
            w.WriteComment("first");
            w.WritePropertyName("a");
            w.WriteComment("before value");
            w.WriteNumber(1);
            w.WriteComment("after value");
            w.WritePropertyName("b");
            w.WriteSequenceStart(CollectionStyle.Flow);
            w.WriteComment("in flow");
            w.WriteString("x");
            w.WriteComment("in flow");
            w.WriteString("y");
            w.WriteComment("in flow");
            w.WriteSequenceEnd();
            w.WriteMappingEnd();
        });

        Assert.StartsWith("# head\n# second line\n", yaml);
        Assert.Contains(" 1 # after value\nb:", yaml);
        Assert.Equal(["a", "1", "b", "x", "y"], ReadScalars(yaml).Select(s => s.Value));
    }

    [Fact]
    public void WriteDocumentStart_SecondDocument_IsSeparatedFromTheFirst()
    {
        var yaml = Write(w =>
        {
            w.WriteString("a");
            w.WriteDocumentStart();
            w.WriteString("b");
            w.WriteDocumentEnd();
            w.WriteString("c");
        });

        Assert.Equal("a\n--- b\n--- c", yaml);
    }

    [Fact]
    public void Write_WithYamlDirective_SeparatesItFromTheDocument()
    {
        var yaml = Write(
            w =>
            {
                w.WriteMappingStart();
                w.WritePropertyName("a");
                w.WriteNumber(1);
                w.WriteMappingEnd();
            },
            new YamlWriterOptions { EmitYamlDirective = true });

        Assert.Equal("%YAML 1.2\n---\na: 1", yaml);
    }

    [Fact]
    public void WriteNumber_KeepsThePrecisionOfEveryType()
    {
        var yaml = Write(w =>
        {
            w.WriteSequenceStart(CollectionStyle.Flow);
            w.WriteNumber(1.10m);
            w.WriteNumber(decimal.MinValue);
            w.WriteNumber(ulong.MaxValue);
            w.WriteNumber(0.1f);
            w.WriteNumber(0.1);
            w.WriteNumber(float.NegativeInfinity);
            w.WriteSequenceEnd();
        });

        Assert.Equal("[1.10, -79228162514264337593543950335, 18446744073709551615, 0.1, 0.1, -.inf]", yaml);
    }

    [Fact]
    public void DefaultScalarStyle_DoubleQuoted_AppliesToStringValuesOnly()
    {
        var yaml = Write(
            w =>
            {
                w.WriteMappingStart();
                w.WritePropertyName("image");
                w.WriteString("nginx");
                w.WritePropertyName("port");
                w.WriteNumber(80);
                w.WritePropertyName("script");
                w.WriteString("a\nb");
                w.WriteMappingEnd();
            },
            new YamlWriterOptions { DefaultScalarStyle = ScalarStyle.DoubleQuoted });

        Assert.Equal("image: \"nginx\"\nport: 80\nscript: \"a\\nb\"", yaml);
    }

    [Fact]
    public void ScalarStyleSelector_OverridesTheDefaultStyle()
    {
        var options = new YamlWriterOptions
        {
            DefaultScalarStyle = ScalarStyle.DoubleQuoted,
            ScalarStyleSelector = value => value.StartsWith("{{") ? ScalarStyle.Verbatim : ScalarStyle.Any
        };

        var yaml = Write(
            w =>
            {
                w.WriteSequenceStart();
                w.WriteString("{{ .Values.port | int }}");
                w.WriteString("text");
                w.WriteString("text", ScalarStyle.Plain);
                w.WriteSequenceEnd();
            },
            options);

        Assert.Equal("- {{ .Values.port | int }}\n- \"text\"\n- text", yaml);
    }

    [Fact]
    public void NewLine_WindowsStyle_IsUsedForStructureAndBlockScalars()
    {
        var yaml = Write(
            w =>
            {
                w.WriteMappingStart();
                w.WritePropertyName("a");
                w.WriteString("x\ny\n");
                w.WritePropertyName("b");
                w.WriteNumber(1);
                w.WriteMappingEnd();
            },
            new YamlWriterOptions { NewLine = "\r\n" });

        Assert.Equal("a: |\r\n  x\r\n  y\r\nb: 1", yaml);
        Assert.Equal(["a", "x\ny\n", "b", "1"], ReadScalars(yaml).Select(s => s.Value));
        Assert.Throws<ArgumentException>(() => new YamlWriterOptions { NewLine = "\r" });
    }

    [Fact]
    public void Write_InvalidStructure_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Write(w => w.WritePropertyName("a")));
        Assert.Throws<InvalidOperationException>(() => Write(w => w.WriteMappingEnd()));
        Assert.Throws<InvalidOperationException>(() => Write(w =>
        {
            w.WriteMappingStart();
            w.WriteSequenceEnd();
        }));
    }
}
