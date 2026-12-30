// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ClusterRole() : BaseKubernetesResource("rbac.authorization.k8s.io/v1", "ClusterRole")
{
    [YamlPropertyName("aggregationRule")]
    public AggregationRuleV1? AggregationRule { get; set; }

    [YamlPropertyName("rules")]
    [KeepEmptyValue]
    public List<PolicyRuleV1> Rules { get; } = [];
}
