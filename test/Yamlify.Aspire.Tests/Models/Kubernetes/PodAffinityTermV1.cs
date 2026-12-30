// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PodAffinityTermV1
{
    [YamlPropertyName("labelSelector")]
    public LabelSelectorV1 LabelSelector { get; set; } = new();

    [YamlPropertyName("namespaceSelector")]
    public LabelSelectorV1 NamespaceSelector { get; set; } = new();

    [YamlPropertyName("matchLabelKeys")]
    public List<string> MatchLabelKeys { get; } = [];

    [YamlPropertyName("mismatchLabelKeys")]
    public List<string> MismatchLabelKeys { get; } = [];

    [YamlPropertyName("namespaces")]
    public List<string> Namespaces { get; } = [];

    [YamlPropertyName("topologyKey")]
    public string TopologyKey { get; set; } = null!;
}
