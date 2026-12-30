// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class Namespace() : BaseKubernetesResource("v1", "Namespace")
{
    [YamlPropertyName("spec")]
    public NamespaceSpecV1 Spec { get; set; } = new();
}
