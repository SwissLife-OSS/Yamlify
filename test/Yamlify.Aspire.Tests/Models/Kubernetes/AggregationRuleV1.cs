// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class AggregationRuleV1
{
    [YamlPropertyName("clusterRoleSelectors")]
    public List<LabelSelectorV1> ClusterRoleSelectors { get; } = [];
}
