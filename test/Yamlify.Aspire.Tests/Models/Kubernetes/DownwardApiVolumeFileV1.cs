// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class DownwardApiVolumeFileV1
{
    [YamlPropertyName("fieldRef")]
    public ObjectFieldSelectorV1? FieldRef { get; set; }

    [YamlPropertyName("mode")]
    public int? Mode { get; set; }

    [YamlPropertyName("path")]
    public string Path { get; set; } = null!;

    [YamlPropertyName("resourceFieldRef")]
    public ResourceFieldSelectorV1? ResourceFieldRef { get; set; }
}
