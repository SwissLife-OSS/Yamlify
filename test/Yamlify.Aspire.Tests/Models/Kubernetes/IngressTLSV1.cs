// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class IngressTLSV1
{
    [YamlPropertyName("secretName")]
    public string SecretName { get; set; } = null!;

    [YamlPropertyName("hosts")]
    public List<string> Hosts { get; } = [];
}
