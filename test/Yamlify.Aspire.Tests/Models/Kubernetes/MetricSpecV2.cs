// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class MetricSpecV2
{
    [YamlPropertyName("containerResource")]
    public ContainerResourceMetricSourceV2? ContainerResource { get; set; }

    [YamlPropertyName("resource")]
    public ResourceMetricSourceV2? Resource { get; set; }

    [YamlPropertyName("type")]
    public string Type { get; set; } = null!;

    [YamlPropertyName("external")]
    public ExternalMetricSourceV2? External { get; set; }

    [YamlPropertyName("pods")]
    public PodsMetricSourceV2? Pods { get; set; }

    [YamlPropertyName("object")]
    public ObjectMetricSourceV2? Object { get; set; }
}
