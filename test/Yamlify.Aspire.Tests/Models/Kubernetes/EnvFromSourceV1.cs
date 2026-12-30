// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class EnvFromSourceV1
{
    [YamlPropertyName("configMapRef")]
    public ConfigMapEnvSourceV1? ConfigMapRef { get; set; }

    [YamlPropertyName("secretRef")]
    public SecretEnvSourceV1? SecretRef { get; set; }

    [YamlPropertyName("prefix")]
    public string? Prefix { get; set; }
}
