// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ConfigMap() : BaseKubernetesResource("v1", "ConfigMap")
{
    [YamlPropertyName("binaryData")]
    public Dictionary<string, string> BinaryData { get; } = [];

    [YamlPropertyName("data")]
    public Dictionary<string, string> Data { get; } = [];

    [YamlPropertyName("immutable")]
    public bool? Immutable { get; set; }
}
