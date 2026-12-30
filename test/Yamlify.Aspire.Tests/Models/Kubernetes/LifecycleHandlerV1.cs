// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class LifecycleHandlerV1
{
    [YamlPropertyName("exec")]
    public ExecActionV1? Exec { get; set; }

    [YamlPropertyName("sleep")]
    public SleepActionV1? Sleep { get; set; }

    [YamlPropertyName("httpGet")]
    public HttpGetActionV1? HttpGet { get; set; }

    [YamlPropertyName("tcpSocket")]
    public TcpSocketActionV1? TcpSocket { get; set; }
}
