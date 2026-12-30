// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ObjectMetricSourceV2
{
    [YamlPropertyName("metric")]
    public MetricIdentifierV2 Metric { get; set; } = new();

    [YamlPropertyName("describedObject")]
    public CrossVersionObjectReferenceV2 DescribedObject { get; set; } = new();

    [YamlPropertyName("target")]
    public MetricTargetV2 Target { get; set; } = new();
}
