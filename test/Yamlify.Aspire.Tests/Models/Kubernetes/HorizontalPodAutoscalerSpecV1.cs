// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HorizontalPodAutoscalerSpecV1
{
    [YamlPropertyName("targetCPUUtilizationPercentage")]
    public int? TargetCPUUtilizationPercentage { get; set; }

    [YamlPropertyName("scaleTargetRef")]
    public CrossVersionObjectReferenceV1 ScaleTargetRef { get; set; } = new();

    [YamlPropertyName("maxReplicas")]
    public int MaxReplicas { get; set; } = 1;

    [YamlPropertyName("minReplicas")]
    public int? MinReplicas { get; set; }
}
