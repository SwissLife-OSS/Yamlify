// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PersistentVolumeSpecV1
{
    [YamlPropertyName("storageClassName")]
    public string StorageClassName { get; set; } = null!;

    [YamlPropertyName("volumeAttributesClassName")]
    public string VolumeAttributesClassName { get; set; } = null!;

    [YamlPropertyName("volumeMode")]
    public string VolumeMode { get; set; } = null!;

    [YamlPropertyName("claimRef")]
    public ObjectReferenceV1? ClaimRef { get; set; }

    [YamlPropertyName("hostPath")]
    public HostPathVolumeSourceV1? HostPath { get; set; }

    [YamlPropertyName("local")]
    public LocalVolumeSourceV1? Local { get; set; }

    [YamlPropertyName("accessModes")]
    public List<string> AccessModes { get; } = [];

    [YamlPropertyName("mountOptions")]
    public List<string> MountOptions { get; } = [];

    [YamlPropertyName("capacity")]
    public Dictionary<string, string> Capacity { get; set; } = [];

    [YamlPropertyName("nodeAffinity")]
    public VolumeNodeAffinityV1? NodeAffinity { get; set; }

    [YamlPropertyName("persistentVolumeReclaimPolicy")]
    public string PersistentVolumeReclaimPolicy { get; set; } = null!;
}
