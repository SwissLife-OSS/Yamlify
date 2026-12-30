// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ReplicaSet() : BaseKubernetesResource("apps/v1", "ReplicaSet")
{
    [YamlPropertyName("spec")]
    public ReplicaSetSpecV1 Spec { get; set; } = new();
}
