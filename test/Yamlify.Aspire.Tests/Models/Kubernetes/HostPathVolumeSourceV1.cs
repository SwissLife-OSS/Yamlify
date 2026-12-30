// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HostPathVolumeSourceV1
{
    [YamlPropertyName("type")]
    public string Type { get; set; } = null!;

    [YamlPropertyName("path")]
    public string Path { get; set; } = null!;
}
