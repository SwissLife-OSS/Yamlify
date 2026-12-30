// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ContainerResourceMetricSourceV2
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("container")]
    public string Container { get; set; } = null!;

    [YamlPropertyName("target")]
    public MetricTargetV2 Target { get; set; } = new();
}
