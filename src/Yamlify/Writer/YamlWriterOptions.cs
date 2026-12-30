using System.Buffers;

namespace Yamlify;

/// <summary>
/// Provides options for configuring a <see cref="Utf8YamlWriter"/>.
/// </summary>
public sealed class YamlWriterOptions
{
    /// <summary>
    /// Gets the default writer options.
    /// </summary>
    public static YamlWriterOptions Default { get; } = new();

    /// <summary>
    /// Gets or sets the number of spaces to use for indentation. Default is 2.
    /// </summary>
    public int IndentSize { get; init; } = 2;

    /// <summary>
    /// Gets or sets a value indicating whether to prefer flow style for small collections.
    /// Default is false (prefer block style).
    /// </summary>
    public bool PreferFlowStyle { get; init; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether to emit the YAML directive (%YAML 1.2).
    /// Default is false.
    /// </summary>
    public bool EmitYamlDirective { get; init; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether to emit document start markers (---).
    /// Default is true for multi-document streams, false for single documents.
    /// </summary>
    public bool EmitDocumentMarkers { get; init; } = false;

    /// <summary>
    /// Gets or sets the maximum line length before wrapping. Default is 80.
    /// </summary>
    public int MaxLineLength { get; init; } = 80;

    /// <summary>
    /// Gets or sets the preferred scalar style for string values. Mapping keys are not affected.
    /// Default is <see cref="ScalarStyle.Any"/> (auto-detect).
    /// A quoted style is used instead for values that cannot be represented in the preferred style.
    /// </summary>
    public ScalarStyle DefaultScalarStyle { get; init; } = ScalarStyle.Any;

    /// <summary>
    /// Gets or sets a callback that chooses the style of individual string values.
    /// It takes precedence over <see cref="DefaultScalarStyle"/>. It is not called for mapping keys
    /// or for values that are written with an explicit style.
    /// </summary>
    public ScalarStyleSelector? ScalarStyleSelector { get; init; }

    /// <summary>
    /// Gets or sets the line break, either "\n" or "\r\n". Default is "\n".
    /// </summary>
    /// <exception cref="ArgumentException">The value is neither "\n" nor "\r\n".</exception>
    public string NewLine
    {
        get;
        init => field = value is "\n" or "\r\n"
            ? value
            : throw new ArgumentException("The line break must be \"\\n\" or \"\\r\\n\".", nameof(value));
    } = "\n";

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="double"/> and <see cref="float"/> values without a
    /// fraction are written with a decimal point, as in <c>1.0</c>. Default is false.
    /// </summary>
    public bool AlwaysWriteDecimalPoint { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether to ignore null values in mappings.
    /// Default is false.
    /// </summary>
    public bool IgnoreNullValues { get; init; } = false;

    /// <summary>
    /// Gets or sets a value indicating whether to indent sequence items relative to their parent key.
    /// When true (default), sequence items are indented:
    /// <code>
    /// resources:
    ///   - name: foo
    /// </code>
    /// When false, sequence items are at the same level as the parent key (compact style):
    /// <code>
    /// resources:
    /// - name: foo
    /// </code>
    /// </summary>
    public bool IndentSequenceItems { get; init; } = true;
}
