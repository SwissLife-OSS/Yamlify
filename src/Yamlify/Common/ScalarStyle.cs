namespace Yamlify;

/// <summary>
/// Specifies the scalar style used in YAML presentation.
/// </summary>
public enum ScalarStyle : byte
{
    /// <summary>
    /// Any style (for reader) or auto-detect best style (for writer).
    /// </summary>
    Any = 0,

    /// <summary>
    /// Plain (unquoted) scalar style.
    /// </summary>
    Plain,

    /// <summary>
    /// Single-quoted scalar style ('value').
    /// </summary>
    SingleQuoted,

    /// <summary>
    /// Double-quoted scalar style ("value").
    /// </summary>
    DoubleQuoted,

    /// <summary>
    /// Literal block scalar style (|).
    /// </summary>
    Literal,

    /// <summary>
    /// Folded block scalar style (>).
    /// </summary>
    Folded,

    /// <summary>
    /// The value is written exactly as given, without quoting, escaping or validation.
    /// </summary>
    /// <remarks>
    /// Use this style only for output that is processed before it is parsed as YAML, for example Helm
    /// template expressions such as <c>{{ .Values.port | int }}</c>. The result may not be valid YAML, and
    /// the reader never reports this style.
    /// </remarks>
    Verbatim
}
