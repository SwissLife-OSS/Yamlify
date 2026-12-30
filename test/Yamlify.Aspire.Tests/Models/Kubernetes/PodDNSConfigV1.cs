// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PodDnsConfigV1
{
    [YamlPropertyName("nameservers")]
    public List<string> Nameservers { get; } = [];

    [YamlPropertyName("options")]
    public List<PodDnsConfigOptionV1> Options { get; } = [];

    [YamlPropertyName("searches")]
    public List<string> Searches { get; } = [];
}
