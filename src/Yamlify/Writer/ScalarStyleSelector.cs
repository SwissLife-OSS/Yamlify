namespace Yamlify;

/// <summary>
/// Chooses the presentation style of a string value.
/// </summary>
/// <param name="value">The string value that is about to be written.</param>
/// <returns>
/// The style to use, or <see cref="ScalarStyle.Any"/> to use the configured default style.
/// </returns>
public delegate ScalarStyle ScalarStyleSelector(ReadOnlySpan<char> value);
