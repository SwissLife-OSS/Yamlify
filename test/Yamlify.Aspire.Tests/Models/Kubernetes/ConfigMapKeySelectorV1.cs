// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ConfigMapKeySelectorV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("optional")]
    public bool? Optional { get; set; }

    [YamlPropertyName("key")]
    public string Key { get; set; } = null!;
}
