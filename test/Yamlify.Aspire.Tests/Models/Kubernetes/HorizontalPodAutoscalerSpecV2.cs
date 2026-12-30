// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HorizontalPodAutoscalerSpecV2
{
    [YamlPropertyName("scaleTargetRef")]
    public CrossVersionObjectReferenceV2 ScaleTargetRef { get; set; } = new();

    [YamlPropertyName("behavior")]
    public HorizontalPodAutoscalerBehaviorV2 Behavior { get; set; } = new();

    [YamlPropertyName("maxReplicas")]
    public int MaxReplicas { get; set; } = 1;

    [YamlPropertyName("metrics")]
    public List<MetricSpecV2> Metrics { get; } = [];

    [YamlPropertyName("minReplicas")]
    public int? MinReplicas { get; set; }
}
