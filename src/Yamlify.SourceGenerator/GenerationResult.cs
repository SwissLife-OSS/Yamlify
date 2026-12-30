using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Yamlify.SourceGenerator;

/// <summary>
/// The output for one serializer context. It holds no symbols, so the compiler can compare it with the
/// previous run and skip the output step when nothing changed.
/// </summary>
internal sealed class GenerationResult(string hintName, string source, ImmutableArray<DiagnosticInfo> diagnostics)
    : IEquatable<GenerationResult>
{
    public string HintName { get; } = hintName;

    public string Source { get; } = source;

    public ImmutableArray<DiagnosticInfo> Diagnostics { get; } = diagnostics;

    public bool Equals(GenerationResult? other) =>
        other is not null
        && HintName == other.HintName
        && Source == other.Source
        && Diagnostics.SequenceEqual(other.Diagnostics);

    public override bool Equals(object? obj) => Equals(obj as GenerationResult);

    public override int GetHashCode() => (HintName, Source).GetHashCode();
}

/// <summary>
/// A diagnostic without references to the compilation.
/// </summary>
internal sealed record DiagnosticInfo(
    DiagnosticDescriptor Descriptor,
    string? FilePath,
    TextSpan Span,
    LinePositionSpan LineSpan,
    string FirstArgument,
    string SecondArgument)
{
    public static DiagnosticInfo Create(
        DiagnosticDescriptor descriptor,
        Location? location,
        string firstArgument,
        string secondArgument) =>
        new(
            descriptor,
            location?.SourceTree?.FilePath,
            location?.SourceSpan ?? default,
            location?.GetLineSpan().Span ?? default,
            firstArgument,
            secondArgument);

    public Diagnostic ToDiagnostic() => Diagnostic.Create(
        Descriptor,
        FilePath is null ? Location.None : Location.Create(FilePath, Span, LineSpan),
        FirstArgument,
        SecondArgument);
}
