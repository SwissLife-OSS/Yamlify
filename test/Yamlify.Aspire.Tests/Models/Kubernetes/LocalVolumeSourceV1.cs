// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class LocalVolumeSourceV1
{
    [YamlPropertyName("fsType")]
    public string FsType { get; set; } = null!;

    [YamlPropertyName("path")]
    public string Path { get; set; } = null!;
}
