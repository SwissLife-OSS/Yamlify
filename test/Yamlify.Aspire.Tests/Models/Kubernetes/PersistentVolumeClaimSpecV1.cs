// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PersistentVolumeClaimSpecV1
{
    [YamlPropertyName("dataSource")]
    public TypedLocalObjectReferenceV1? DataSource { get; set; }

    [YamlPropertyName("storageClassName")]
    [KeepEmptyValue]
    public string? StorageClassName { get; set; } = null;

    [YamlPropertyName("volumeAttributesClassName")]
    public string VolumeAttributesClassName { get; set; } = null!;

    [YamlPropertyName("volumeMode")]
    public string? VolumeMode { get; set; }

    [YamlPropertyName("volumeName")]
    public string? VolumeName { get; set; }

    [YamlPropertyName("dataSourceRef")]
    public TypedObjectReferenceV1? DataSourceRef { get; set; }

    [YamlPropertyName("selector")]
    public LabelSelectorV1? Selector { get; set; }

    [YamlPropertyName("accessModes")]
    public List<string> AccessModes { get; } = [];

    [YamlPropertyName("resources")]
    public VolumeResourceRequirementsV1 Resources { get; set; } = new();
}
