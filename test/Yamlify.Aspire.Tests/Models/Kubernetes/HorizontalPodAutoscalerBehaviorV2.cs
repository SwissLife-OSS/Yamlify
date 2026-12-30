// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HorizontalPodAutoscalerBehaviorV2
{
    [YamlPropertyName("scaleDown")]
    public HpaScalingRulesV2 ScaleDown { get; set; } = new();

    [YamlPropertyName("scaleUp")]
    public HpaScalingRulesV2 ScaleUp { get; set; } = new();
}
