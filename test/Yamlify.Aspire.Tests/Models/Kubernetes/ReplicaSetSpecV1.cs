// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ReplicaSetSpecV1
{
    [YamlPropertyName("template")]
    public PodTemplateSpecV1 Template { get; set; } = new();

    [YamlPropertyName("selector")]
    public LabelSelectorV1 Selector { get; set; } = new();

    [YamlPropertyName("minReadySeconds")]
    public int? MinReadySeconds { get; set; }

    [YamlPropertyName("replicas")]
    public int? Replicas { get; set; }
}
