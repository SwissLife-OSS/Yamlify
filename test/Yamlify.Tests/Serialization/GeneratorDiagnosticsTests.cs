using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Yamlify.Serialization;
using Yamlify.SourceGenerator;

namespace Yamlify.Tests.Serialization;

/// <summary>
/// Tests for the errors and warnings that the source generator reports.
/// </summary>
public class GeneratorDiagnosticsTests
{
    [Theory]
    [InlineData("public object? Value { get; set; }")]
    [InlineData("public dynamic? Value { get; set; }")]
    [InlineData("public Dictionary<string, List<object>>? Value { get; set; }")]
    public void UntypedMember_ReportsError(string member)
    {
        var types = $"public class Model {{ {member} }}";

        var diagnostic = Assert.Single(Run(types));

        Assert.Equal("YAML002", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains("'Value' in type 'Model'", diagnostic.GetMessage());
        Assert.Equal("Value", GetText(diagnostic, types));
    }

    [Theory]
    [InlineData("public YamlValue? Value { get; set; }")]
    [InlineData("[YamlIgnore] public object? Value { get; set; }")]
    [InlineData("[YamlConverter(typeof(AnyConverter))] public object? Value { get; set; }")]
    public void UntypedMember_IsTypedIgnoredOrConverted_ReportsNothing(string member)
    {
        var diagnostics = Run($$"""
            public class Model { {{member}} }

            public class AnyConverter : YamlConverter<object?>
            {
                public override object? Read(ref Yamlify.Utf8YamlReader reader, YamlSerializerOptions options)
                {
                    reader.Skip();
                    return null;
                }

                public override void Write(Yamlify.Utf8YamlWriter writer, object? value, YamlSerializerOptions options) =>
                    writer.WriteNull();
            }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void UnregisteredType_ReportsWarning()
    {
        var diagnostic = Assert.Single(Run("""
            public class Other;
            public class Model { public List<Other>? Others { get; set; } }
            """));

        Assert.Equal("YAML003", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Contains("'Other' used by 'Model.Others'", diagnostic.GetMessage());
    }

    [Fact]
    public void DuplicateName_ReportsError()
    {
        const string types = """
            public class Model
            {
                public string? Name { get; set; }

                [YamlPropertyName("name")]
                public string? Title { get; set; }
            }
            """;

        var diagnostic = Assert.Single(Run(types));

        Assert.Equal("YAML004", diagnostic.Id);
        Assert.Equal("Title", GetText(diagnostic, types));
    }

    [Fact]
    public void SiblingDiscriminator_ForUnknownProperty_ReportsError()
    {
        var diagnostic = Assert.Single(Run("""
            public class Model
            {
                [YamlSiblingDiscriminator("Kind")]
                [YamlDiscriminatorMapping("model", typeof(Model))]
                public Model? Child { get; set; }
            }
            """));

        Assert.Equal("YAML005", diagnostic.Id);
    }

    [Fact]
    public void PropertyOrder_InContextWithAlphabeticalOrder_ReportsError()
    {
        var diagnostic = Assert.Single(Run(
            "public class Model { [YamlPropertyOrder(1)] public string? Name { get; set; } }",
            "[YamlSourceGenerationOptions(PropertyOrdering = YamlPropertyOrdering.Alphabetical)]"));

        Assert.Equal("YAML001", diagnostic.Id);
    }

    /// <summary>
    /// Runs the generator for a context with the class <c>Model</c>. Returns its diagnostics together with the
    /// errors of the compiler, which must not have any for the generated code.
    /// </summary>
    private static List<Diagnostic> Run(string types, string contextAttributes = "")
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Append(typeof(YamlSerializer).Assembly.Location)
            .Distinct()
            .Select(path => MetadataReference.CreateFromFile(path));

        var compilation = CSharpCompilation.Create(
            "Generated",
            [CSharpSyntaxTree.ParseText(CreateSource(types, contextAttributes))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        CSharpGeneratorDriver
            .Create(new YamlSourceGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out var result, out var diagnostics);

        return diagnostics
            .Concat(result.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
            .ToList();
    }

    private static string CreateSource(string types, string contextAttributes = "") =>
        $$"""
            #nullable enable
            using System.Collections.Generic;
            using Yamlify.Serialization;

            {{types}}

            {{contextAttributes}}
            [YamlSerializable(typeof(Model))]
            public partial class Context : YamlSerializerContext;
            """;

    private static string GetText(Diagnostic diagnostic, string types) =>
        CreateSource(types).Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length);
}
