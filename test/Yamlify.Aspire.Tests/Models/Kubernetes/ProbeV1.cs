// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ProbeV1
{
    [YamlPropertyName("exec")]
    public ExecActionV1? Exec { get; set; }

    [YamlPropertyName("grpc")]
    public GrpcActionV1? Grpc { get; set; }

    [YamlPropertyName("failureThreshold")]
    public int? FailureThreshold { get; set; }

    [YamlPropertyName("successThreshold")]
    public int? SuccessThreshold { get; set; }

    [YamlPropertyName("initialDelaySeconds")]
    public int? InitialDelaySeconds { get; set; }

    [YamlPropertyName("periodSeconds")]
    public int? PeriodSeconds { get; set; }

    [YamlPropertyName("terminationGracePeriodSeconds")]
    public long? TerminationGracePeriodSeconds { get; set; }

    [YamlPropertyName("timeoutSeconds")]
    public int? TimeoutSeconds { get; set; }

    [YamlPropertyName("httpGet")]
    public HttpGetActionV1? HttpGet { get; set; }

    [YamlPropertyName("tcpSocket")]
    public TcpSocketActionV1? TcpSocket { get; set; }
}
