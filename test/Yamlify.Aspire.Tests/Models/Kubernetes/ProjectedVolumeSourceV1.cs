// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ProjectedVolumeSourceV1
{
    [YamlPropertyName("defaultMode")]
    public int? DefaultMode { get; set; }

    [YamlPropertyName("sources")]
    public List<VolumeProjectionV1> Sources { get; } = [];
}
