// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PodTemplate() : BaseKubernetesResource("v1", "PodTemplate")
{
    [YamlPropertyName("template")]
    public PodTemplateSpecV1 Template { get; set; } = new();
}
