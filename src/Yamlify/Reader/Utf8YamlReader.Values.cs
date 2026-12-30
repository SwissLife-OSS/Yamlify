using System.Buffers.Text;
using System.Globalization;

namespace Yamlify;

public ref partial struct Utf8YamlReader
{
    private readonly bool TryParseInteger(out long value)
    {
        if (_valueSpan.StartsWith("0x"u8))
        {
            return long.TryParse(
                _valueSpan[2..],
                NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture,
                out value);
        }

        if (_valueSpan.StartsWith("0o"u8))
        {
            return TryParseOctal(_valueSpan[2..], out value);
        }

        if (Utf8Parser.TryParse(_valueSpan, out value, out var consumed) && consumed == _valueSpan.Length)
        {
            return true;
        }

        value = 0;
        return false;
    }

    private static bool TryParseOctal(ReadOnlySpan<byte> digits, out long value)
    {
        value = 0;
        foreach (var digit in digits)
        {
            if (digit is < (byte)'0' or > (byte)'7' || value > long.MaxValue >> 3)
            {
                value = 0;
                return false;
            }

            value = (value << 3) | (uint)(digit - '0');
        }

        return !digits.IsEmpty;
    }

    private static bool IsNullValue(ReadOnlySpan<byte> value)
        => value.SequenceEqual("null"u8)
            || value.SequenceEqual("Null"u8)
            || value.SequenceEqual("NULL"u8)
            || value.SequenceEqual("~"u8);

    private readonly bool TryMatchBoolean(out bool value)
    {
        value = _valueSpan.SequenceEqual("true"u8)
            || _valueSpan.SequenceEqual("True"u8)
            || _valueSpan.SequenceEqual("TRUE"u8);

        return value
            || _valueSpan.SequenceEqual("false"u8)
            || _valueSpan.SequenceEqual("False"u8)
            || _valueSpan.SequenceEqual("FALSE"u8);
    }

    private readonly bool TryMatchSpecialFloat(out double value)
    {
        var isSigned = _valueSpan[0] is (byte)'+' or (byte)'-';
        var unsigned = isSigned ? _valueSpan[1..] : _valueSpan;

        if (unsigned.SequenceEqual(".inf"u8) || unsigned.SequenceEqual(".Inf"u8) || unsigned.SequenceEqual(".INF"u8))
        {
            value = _valueSpan[0] == '-' ? double.NegativeInfinity : double.PositiveInfinity;
            return true;
        }

        if (_valueSpan.SequenceEqual(".nan"u8) || _valueSpan.SequenceEqual(".NaN"u8) || _valueSpan.SequenceEqual(".NAN"u8))
        {
            value = double.NaN;
            return true;
        }

        value = default;
        return false;
    }
}
