// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class FileKeySelectorV1
{
    [YamlPropertyName("volumeName")]
    public string VolumeName { get; set; } = null!;

    [YamlPropertyName("path")]
    public string Path { get; set; } = null!;

    [YamlPropertyName("key")]
    public string Key { get; set; } = null!;

    [YamlPropertyName("optional")]
    public bool? Optional { get; set; }
}
