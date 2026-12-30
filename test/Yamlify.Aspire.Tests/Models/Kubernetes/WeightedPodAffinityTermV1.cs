// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class WeightedPodAffinityTermV1
{
    [YamlPropertyName("podAffinityTerm")]
    public PodAffinityTermV1 PodAffinityTerm { get; set; } = new();

    [YamlPropertyName("weight")]
    public int Weight { get; set; }
}
