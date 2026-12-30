// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class EphemeralVolumeSourceV1
{
    [YamlPropertyName("volumeClaimTemplate")]
    public PersistentVolumeClaimTemplateV1 VolumeClaimTemplate { get; set; } = new();
}
