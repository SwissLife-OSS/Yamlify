// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class TolerationV1
{
    [YamlPropertyName("value")]
    public string Value { get; set; } = null!;

    [YamlPropertyName("operator")]
    public string Operator { get; set; } = null!;

    [YamlPropertyName("tolerationSeconds")]
    public long? TolerationSeconds { get; set; }

    [YamlPropertyName("effect")]
    public string Effect { get; set; } = null!;

    [YamlPropertyName("key")]
    public string Key { get; set; } = null!;
}
