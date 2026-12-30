// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class AffinityV1
{
    [YamlPropertyName("nodeAffinity")]
    public NodeAffinityV1 NodeAffinity { get; set; } = new();

    [YamlPropertyName("podAffinity")]
    public PodAffinityV1 PodAffinity { get; set; } = new();

    [YamlPropertyName("podAntiAffinity")]
    public PodAntiAffinityV1 PodAntiAffinity { get; set; } = new();
}
