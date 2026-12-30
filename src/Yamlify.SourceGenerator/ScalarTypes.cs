using System;
using Microsoft.CodeAnalysis;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Code for a type that is written as a single scalar.
/// </summary>
/// <param name="Condition">
/// Returns the condition under which the current scalar is valid. The argument is the name of the variable that
/// the condition declares.
/// </param>
/// <param name="Value">Returns the converted value, given the name of that variable.</param>
/// <param name="Write">Returns the statement that writes a value.</param>
/// <param name="ToText">Returns the text of a value that is used as a mapping key.</param>
/// <param name="Expected">Describes a valid scalar in error messages.</param>
internal sealed record ScalarType(
    Func<string, string> Condition,
    Func<string, string> Value,
    Func<string, string> Write,
    Func<string, string> ToText,
    string Expected);

/// <summary>
/// The types that are read from and written as scalars without a converter.
/// </summary>
internal static class ScalarTypes
{
    private const string Invariant = "global::System.Globalization.CultureInfo.InvariantCulture";
    private const string Styles = "global::System.Globalization.NumberStyles";

    public static ScalarType? Find(ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Enum)
        {
            return Text(
                $"a value of the enum '{type.Name}'",
                variable => $"global::System.Enum.TryParse<{type.FullName()}>(reader.GetString(), true, out var {variable})",
                value => $"{value}.ToString()");
        }

        return type.SpecialType switch
        {
            SpecialType.System_String => Text(
                "a string",
                variable => $"reader.GetString() is {{ }} {variable}",
                value => value),
            SpecialType.System_Boolean => new ScalarType(
                variable => $"reader.TryGetBoolean(out var {variable})",
                variable => variable,
                value => $"writer.WriteBoolean({value});",
                value => $"({value} ? \"true\" : \"false\")",
                "a boolean"),
            SpecialType.System_Byte => Integer("byte", "int"),
            SpecialType.System_SByte => Integer("sbyte", "int"),
            SpecialType.System_Int16 => Integer("short", "int"),
            SpecialType.System_UInt16 => Integer("ushort", "int"),
            SpecialType.System_UInt32 => Integer("uint", "long"),
            SpecialType.System_Int32 => Number(Integral("int"), variable => $"reader.TryGetInt32(out var {variable})"),
            SpecialType.System_Int64 => Number(Integral("long"), variable => $"reader.TryGetInt64(out var {variable})"),
            SpecialType.System_UInt64 => Number(
                Integral("ulong"),
                variable => $"ulong.TryParse(reader.GetString(), {Styles}.AllowLeadingSign, {Invariant}, out var {variable})"),
            SpecialType.System_Decimal => Number(
                "a decimal number",
                variable => $"decimal.TryParse(reader.GetString(), {Styles}.Float, {Invariant}, out var {variable})"),
            SpecialType.System_Double => Number("a number", variable => $"reader.TryGetDouble(out var {variable})"),
            SpecialType.System_Single => Number("a number", variable => $"reader.TryGetDouble(out var {variable})") with
            {
                Value = variable => $"(float){variable}"
            },
            SpecialType.System_Char => Text(
                "a single character",
                variable => $"reader.GetString() is {{ Length: 1 }} {variable}",
                value => $"{value}.ToString()") with
            {
                Value = variable => $"{variable}[0]"
            },
            SpecialType.System_DateTime => RoundTripDate("DateTime", "a date and time"),
            _ => FindByName(type)
        };
    }

    private static ScalarType? FindByName(ITypeSymbol type)
    {
        if (type.ContainingNamespace is not { Name: "System", ContainingNamespace.IsGlobalNamespace: true })
        {
            return null;
        }

        return type.MetadataName switch
        {
            "DateTimeOffset" => RoundTripDate("DateTimeOffset", "a date and time"),
            "DateOnly" => Date("DateOnly", "a date"),
            "TimeOnly" => Date("TimeOnly", "a time"),
            "TimeSpan" => Text(
                "a time span",
                variable => $"global::System.TimeSpan.TryParse(reader.GetString(), {Invariant}, out var {variable})",
                value => $"{value}.ToString(\"c\", {Invariant})"),
            "Guid" => Text(
                "a GUID",
                variable => $"global::System.Guid.TryParse(reader.GetString(), out var {variable})",
                value => $"{value}.ToString()"),
            "Uri" => Text(
                "a URI",
                variable => $"!reader.IsNull() && global::System.Uri.TryCreate(reader.GetString(), global::System.UriKind.RelativeOrAbsolute, out var {variable})",
                value => $"{value}.OriginalString"),
            _ => null
        };
    }

    private static string Integral(string type) => $"an integer in the range of '{type}'";

    private static ScalarType Number(string expected, Func<string, string> condition) => new(
        condition,
        variable => variable,
        value => $"writer.WriteNumber({value});",
        value => $"{value}.ToString({Invariant})",
        expected);

    private static ScalarType Integer(string type, string written) => new(
        variable => $"reader.TryGetInt64(out var {variable}) && {variable} is >= {type}.MinValue and <= {type}.MaxValue",
        variable => $"({type}){variable}",
        value => $"writer.WriteNumber(({written}){value});",
        value => $"{value}.ToString({Invariant})",
        Integral(type));

    // Without RoundtripKind a UTC value would be converted to the time zone of the machine.
    private static ScalarType RoundTripDate(string type, string expected) => Text(
        expected,
        variable => $"global::System.{type}.TryParse(reader.GetString(), {Invariant}, global::System.Globalization.DateTimeStyles.RoundtripKind, out var {variable})",
        value => $"{value}.ToString(\"O\", {Invariant})");

    private static ScalarType Date(string type, string expected) => Text(
        expected,
        variable => $"global::System.{type}.TryParse(reader.GetString(), {Invariant}, out var {variable})",
        value => $"{value}.ToString(\"O\", {Invariant})");

    private static ScalarType Text(string expected, Func<string, string> condition, Func<string, string> toText) => new(
        condition,
        variable => variable,
        value => $"writer.WriteString({toText(value)});",
        toText,
        expected);
}
