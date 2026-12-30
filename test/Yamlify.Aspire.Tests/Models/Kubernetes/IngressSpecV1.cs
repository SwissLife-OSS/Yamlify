// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class IngressSpecV1
{
    [YamlPropertyName("defaultBackend")]
    public IngressBackendV1 DefaultBackend { get; set; } = null!;

    [YamlPropertyName("ingressClassName")]
    public string IngressClassName { get; set; } = null!;

    [YamlPropertyName("rules")]
    public List<IngressRuleV1> Rules { get; } = [];

    [YamlPropertyName("tls")]
    public List<IngressTLSV1> Tls { get; } = [];
}
