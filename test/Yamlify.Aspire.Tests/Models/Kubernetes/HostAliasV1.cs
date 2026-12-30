// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HostAliasV1
{
    [YamlPropertyName("ip")]
    public string Ip { get; set; } = null!;

    [YamlPropertyName("hostnames")]
    public List<string> Hostnames { get; } = [];
}
