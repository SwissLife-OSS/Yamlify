using System.Text.RegularExpressions;

namespace Yamlify.Aspire.Tests;

/// <summary>
/// The quoting rules of <c>HelmExtensions.ShouldDoubleQuoteString</c> in Aspire: Helm expressions that control the
/// output, quote it themselves or produce a number stay plain, every other string is double-quoted.
/// </summary>
internal static partial class HelmScalarStyle
{
    public static ScalarStyle Select(ReadOnlySpan<char> value)
    {
        if (FlowControl().IsMatch(value) || QuotedTemplate().IsMatch(value))
        {
            return ScalarStyle.Verbatim;
        }

        return SingleExpression().IsMatch(value) && NumericExpression().IsMatch(value)
            ? ScalarStyle.Verbatim
            : ScalarStyle.DoubleQuoted;
    }

    [GeneratedRegex(@"^\{\{\s*if\b")]
    private static partial Regex FlowControl();

    [GeneratedRegex(@"^\{\{\s*tpl\b.*\|\s*quote\s*\}\}$")]
    private static partial Regex QuotedTemplate();

    [GeneratedRegex(@"\{\{[^}]*\|\s*(int|int64|float64)\s*\}\}")]
    private static partial Regex NumericExpression();

    [GeneratedRegex(@"((?<=^\{\{\s*)(?:[^{}]+?)(?=(?:\}\}$)))")]
    private static partial Regex SingleExpression();
}
