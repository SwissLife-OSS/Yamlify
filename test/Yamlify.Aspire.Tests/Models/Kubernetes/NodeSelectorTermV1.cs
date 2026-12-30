// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class NodeSelectorTermV1
{
    [YamlPropertyName("matchExpressions")]
    public List<NodeSelectorRequirementV1> MatchExpressions { get; } = [];

    [YamlPropertyName("matchFields")]
    public List<NodeSelectorRequirementV1> MatchFields { get; } = [];
}
