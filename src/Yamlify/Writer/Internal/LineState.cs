namespace Yamlify;

/// <summary>
/// Describes what precedes the current write position on the line.
/// </summary>
internal enum LineState : byte
{
    /// <summary>Nothing was written on the line.</summary>
    Start,

    /// <summary>An indicator including its separating space ("- "); a nested block collection can start on the line.</summary>
    AfterIndicator,

    /// <summary>A key, tag, anchor or document marker; a value on the line must be separated by a space.</summary>
    NeedsSpace,

    /// <summary>A complete node; the next block entry starts on a new line.</summary>
    Complete
}
