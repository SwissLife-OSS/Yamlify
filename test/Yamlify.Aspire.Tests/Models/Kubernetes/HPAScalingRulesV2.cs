// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HpaScalingRulesV2
{
    [YamlPropertyName("policies")]
    public List<HpaScalingPolicyV2> Policies { get; } = [];

    [YamlPropertyName("stabilizationWindowSeconds")]
    public int? StabilizationWindowSeconds { get; set; }

    [YamlPropertyName("selectPolicy")]
    public string SelectPolicy { get; set; } = null!;
}
