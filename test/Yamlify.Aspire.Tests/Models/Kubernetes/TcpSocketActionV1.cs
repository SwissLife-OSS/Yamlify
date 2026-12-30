// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class TcpSocketActionV1
{
    [YamlPropertyName("host")]
    public string Host { get; set; } = null!;

    [YamlPropertyName("port")]
    public int Port { get; set; }
}
