// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class VolumeV1
{
    [YamlPropertyName("image")]
    public ImageVolumeSourceV1? Image { get; set; }

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("hostPath")]
    public HostPathVolumeSourceV1? HostPath { get; set; }

    [YamlPropertyName("ephemeral")]
    public EphemeralVolumeSourceV1? Ephemeral { get; set; }

    [YamlPropertyName("persistentVolumeClaim")]
    public PersistentVolumeClaimVolumeSourceV1? PersistentVolumeClaim { get; set; }

    [YamlPropertyName("configMap")]
    public ConfigMapVolumeSourceV1? ConfigMap { get; set; }

    [YamlPropertyName("emptyDir")]
    public EmptyDirVolumeSourceV1? EmptyDir { get; set; }

    [YamlPropertyName("secret")]
    public SecretVolumeSourceV1? Secret { get; set; }

    [YamlPropertyName("csi")]
    public CsiVolumeSourceV1? Csi { get; set; }

    [YamlPropertyName("projected")]
    public ProjectedVolumeSourceV1? Projected { get; set; }
}
