using System;
using System.Text;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Builds C# source text and keeps track of the indentation.
/// </summary>
internal sealed class CodeWriter
{
    private readonly StringBuilder _builder = new();
    private int _indent;
    private int _localCount;

    public void Line() => _builder.Append('\n');

    public void Line(string text) => _builder.Append(' ', _indent * 4).Append(text).Append('\n');

    /// <summary>
    /// Writes a header followed by a block in braces, which is closed when the result is disposed.
    /// </summary>
    public Scope Block(string header, string closing = "}")
    {
        Line(header);
        Line("{");
        _indent++;

        return new Scope(this, closing);
    }

    /// <summary>
    /// Returns a name for a local variable that is unique in the generated file.
    /// </summary>
    public string Local(string name) => $"{name}{++_localCount}";

    public override string ToString() => _builder.ToString();

    public readonly struct Scope(CodeWriter writer, string closing) : IDisposable
    {
        public void Dispose()
        {
            writer._indent--;
            writer.Line(closing);
        }
    }
}
