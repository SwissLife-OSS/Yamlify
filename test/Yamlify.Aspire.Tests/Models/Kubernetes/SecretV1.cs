// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class Secret() : BaseKubernetesResource("v1", "Secret")
{
    [YamlPropertyName("data")]
    public Dictionary<string, string> Data { get; } = [];

    [YamlPropertyName("stringData")]
    public Dictionary<string, string> StringData { get; } = [];

    [YamlPropertyName("immutable")]
    public bool? Immutable { get; set; } = null!;

    [YamlPropertyName("type")]
    public string Type { get; set; } = "Opaque";
}
