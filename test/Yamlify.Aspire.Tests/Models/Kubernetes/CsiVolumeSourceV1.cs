// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class CsiVolumeSourceV1
{
    [YamlPropertyName("driver")]
    public string Driver { get; set; } = null!;

    [YamlPropertyName("readOnly")]
    public bool? ReadOnly { get; set; }

    [YamlPropertyName("fsType")]
    public string? FsType { get; set; }

    [YamlPropertyName("volumeAttributes")]
    public Dictionary<string, string> VolumeAttributes { get; } = [];

    [YamlPropertyName("nodePublishSecretRef")]
    public LocalObjectReferenceV1? NodePublishSecretRef { get; set; }
}
