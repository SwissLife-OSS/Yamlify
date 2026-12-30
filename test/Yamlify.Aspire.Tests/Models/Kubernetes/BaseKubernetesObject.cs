// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public abstract class BaseKubernetesObject(string? apiVersion = null, string? kind = null)
{
    [YamlPropertyName("kind")]
    [YamlPropertyOrder(-2)]
    public string? Kind { get; set; } = kind;

    [YamlPropertyName("apiVersion")]
    [YamlPropertyOrder(-3)]
    public string? ApiVersion { get; set; } = apiVersion;
}
