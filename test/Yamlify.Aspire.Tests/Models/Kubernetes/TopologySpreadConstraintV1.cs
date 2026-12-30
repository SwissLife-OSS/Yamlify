// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class TopologySpreadConstraintV1
{
    [YamlPropertyName("whenUnsatisfiable")]
    public string? WhenUnsatisfiable { get; set; }

    [YamlPropertyName("labelSelector")]
    public LabelSelectorV1 LabelSelector { get; set; } = new();

    [YamlPropertyName("matchLabelKeys")]
    public List<string> MatchLabelKeys { get; } = [];

    [YamlPropertyName("minDomains")]
    public int? MinDomains { get; set; }

    [YamlPropertyName("maxSkew")]
    public int? MaxSkew { get; set; }

    [YamlPropertyName("nodeAffinityPolicy")]
    public string? NodeAffinityPolicy { get; set; }

    [YamlPropertyName("nodeTaintsPolicy")]
    public string? NodeTaintsPolicy { get; set; }

    [YamlPropertyName("topologyKey")]
    public string? TopologyKey { get; set; }
}
