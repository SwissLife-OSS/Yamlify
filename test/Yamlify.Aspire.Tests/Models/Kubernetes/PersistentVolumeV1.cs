// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PersistentVolume() : BaseKubernetesResource("v1", "PersistentVolume")
{
    [YamlPropertyName("spec")]
    public PersistentVolumeSpecV1 Spec { get; set; } = new();
}
