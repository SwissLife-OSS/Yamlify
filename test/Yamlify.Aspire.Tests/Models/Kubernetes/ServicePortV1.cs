// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ServicePortV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("appProtocol")]
    public string AppProtocol { get; set; } = null!;

    [YamlPropertyName("protocol")]
    public string Protocol { get; set; } = null!;

    [YamlPropertyName("nodePort")]
    public int? NodePort { get; set; }

    [YamlPropertyName("port")]
    public Int32OrStringV1 Port { get; set; } = null!;

    [YamlPropertyName("targetPort")]
    public Int32OrStringV1 TargetPort { get; set; } = null!;
}
