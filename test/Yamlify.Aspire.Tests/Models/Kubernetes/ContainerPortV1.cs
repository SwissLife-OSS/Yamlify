// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ContainerPortV1
{
    [YamlPropertyName("hostIP")]
    public string HostIp { get; set; } = null!;

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("protocol")]
    public string Protocol { get; set; } = null!;

    [YamlPropertyName("containerPort")]
    public Int32OrStringV1? ContainerPort { get; set; }

    [YamlPropertyName("hostPort")]
    public Int32OrStringV1? HostPort { get; set; }
}
