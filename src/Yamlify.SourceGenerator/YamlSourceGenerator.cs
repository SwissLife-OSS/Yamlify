using System.Linq;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Generates the serialization code for classes derived from <c>YamlSerializerContext</c>. The generated code uses
/// no reflection and works with ahead-of-time compilation.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class YamlSourceGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var results = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => IsCandidate(node),
                static (syntaxContext, cancellationToken) => Generate(syntaxContext, cancellationToken))
            .Where(static result => result is not null);

        context.RegisterSourceOutput(results, static (output, result) =>
        {
            foreach (var diagnostic in result!.Diagnostics)
            {
                output.ReportDiagnostic(diagnostic.ToDiagnostic());
            }

            output.AddSource(result.HintName, SourceText.From(result.Source, Encoding.UTF8));
        });
    }

    private static bool IsCandidate(SyntaxNode node) =>
        node is ClassDeclarationSyntax { AttributeLists.Count: > 0 } declaration
        && declaration.Modifiers.Any(SyntaxKind.PartialKeyword);

    private static GenerationResult? Generate(GeneratorSyntaxContext syntaxContext, CancellationToken cancellationToken)
    {
        if (syntaxContext.SemanticModel.GetDeclaredSymbol(syntaxContext.Node, cancellationToken) is not INamedTypeSymbol symbol
            || !symbol.SelfAndBaseTypes().Skip(1).Any(type => type.IsYamlify("YamlSerializerContext"))
            || !IsFirstCandidate(symbol, syntaxContext.Node, cancellationToken)
            || ContextParser.Parse(symbol) is not { } model)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var name = symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat).Replace('<', '{').Replace('>', '}');

        return new GenerationResult(
            $"{name}.g.cs",
            ContextEmitter.Emit(model, syntaxContext.SemanticModel.Compilation),
            ContextValidator.Validate(model));
    }

    /// <summary>
    /// Returns whether the node is the declaration to generate for. The attributes can be spread over several
    /// partial declarations, but there must be only one output for a class.
    /// </summary>
    private static bool IsFirstCandidate(INamedTypeSymbol symbol, SyntaxNode node, CancellationToken cancellationToken) =>
        symbol.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax(cancellationToken))
            .FirstOrDefault(IsCandidate) == node;
}
