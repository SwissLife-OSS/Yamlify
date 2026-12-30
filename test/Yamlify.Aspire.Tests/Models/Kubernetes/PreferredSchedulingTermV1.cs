// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PreferredSchedulingTermV1
{
    [YamlPropertyName("preference")]
    public NodeSelectorTermV1 Preference { get; set; } = new();

    [YamlPropertyName("weight")]
    public int Weight { get; set; }
}
