// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HpaScalingPolicyV2
{
    [YamlPropertyName("type")]
    public string Type { get; set; } = null!;

    [YamlPropertyName("value")]
    public int Value { get; set; }

    [YamlPropertyName("periodSeconds")]
    public int PeriodSeconds { get; set; }
}
