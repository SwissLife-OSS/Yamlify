// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class IngressRuleV1
{
    [YamlPropertyName("http")]
    public HttpIngressRuleValueV1 Http { get; set; } = new();

    [YamlPropertyName("host")]
    public string Host { get; set; } = null!;
}
