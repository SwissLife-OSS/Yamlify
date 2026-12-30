// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class SecretVolumeSourceV1
{
    [YamlPropertyName("defaultMode")]
    public int? DefaultMode { get; set; }

    [YamlPropertyName("secretName")]
    public string SecretName { get; set; } = null!;

    [YamlPropertyName("optional")]
    public bool? Optional { get; set; }

    [YamlPropertyName("items")]
    public List<KeyToPathV1> Items { get; } = [];
}
