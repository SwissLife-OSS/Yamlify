// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

[YamlConverter(typeof(Int32OrStringYamlConverter))]
public sealed record Int32OrStringV1(int? Number = null, string? Text = null) : IEquatable<int>, IEquatable<string>
{
    public Int32OrStringV1(int value) : this(Number: value)
    { }

    public Int32OrStringV1(string? value) : this(
        int.TryParse(value, out var intValue) ? intValue : null,
        !int.TryParse(value, out _) ? value : null)
    { }

    public string? Value =>
        Number?.ToString(CultureInfo.InvariantCulture) ?? Text;

    public bool Equals(int other) =>
        Number == other;

    public bool Equals(string? other) =>
        Text == other;

    public override string? ToString() => Value;

    public static explicit operator int(Int32OrStringV1 value) =>
        value.Number ?? throw new InvalidCastException("The specified value is not an Int32.");

    public static explicit operator string?(Int32OrStringV1? value) =>
        value?.Text ?? value?.Number?.ToString(CultureInfo.InvariantCulture);

    public static implicit operator Int32OrStringV1(int value)
    {
        return new(value);
    }

    public static implicit operator Int32OrStringV1?(string? value)
    {
        return value is not null ? new Int32OrStringV1(value) : null;
    }

    public static bool operator ==(Int32OrStringV1? left, int right)
    {
        return left is not null && left.Equals(right);
    }

    public static bool operator !=(Int32OrStringV1? left, int right)
    {
        if (left is null)
        {
            return true;
        }

        return !left.Equals(right);
    }

    public static bool operator ==(Int32OrStringV1? left, string? right)
    {
        if (left is null && right is null)
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return left.Equals(right);
    }

    public static bool operator !=(Int32OrStringV1? left, string? right)
    {
        if (left is null && right is null)
        {
            return false;
        }

        if (left is null || right is null)
        {
            return true;
        }

        return !left.Equals(right);
    }
}
