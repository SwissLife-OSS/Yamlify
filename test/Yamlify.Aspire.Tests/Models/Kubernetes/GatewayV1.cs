// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class GatewayV1() : BaseKubernetesResource("gateway.networking.k8s.io/v1", "Gateway")
{
    [YamlPropertyName("spec")]
    public GatewaySpecV1 Spec { get; set; } = new();
}

public sealed class GatewaySpecV1
{
    [YamlPropertyName("gatewayClassName")]
    public string GatewayClassName { get; set; } = null!;

    [YamlPropertyName("listeners")]
    public List<GatewayListenerV1> Listeners { get; } = [];
}

public sealed class GatewayListenerV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("protocol")]
    public string Protocol { get; set; } = null!;

    [YamlPropertyName("port")]
    public int Port { get; set; }

    [YamlPropertyName("hostname")]
    public string? Hostname { get; set; }

    [YamlPropertyName("tls")]
    public GatewayTlsConfigV1? Tls { get; set; }

    [YamlPropertyName("allowedRoutes")]
    public GatewayAllowedRoutesV1? AllowedRoutes { get; set; }
}

public sealed class GatewayTlsConfigV1
{
    [YamlPropertyName("mode")]
    public string Mode { get; set; } = "Terminate";

    [YamlPropertyName("certificateRefs")]
    public List<GatewayCertificateRefV1> CertificateRefs { get; } = [];
}

public sealed class GatewayCertificateRefV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;
}

public sealed class GatewayAllowedRoutesV1
{
    [YamlPropertyName("namespaces")]
    public GatewayRouteNamespacesV1? Namespaces { get; set; }
}

public sealed class GatewayRouteNamespacesV1
{
    [YamlPropertyName("from")]
    public string From { get; set; } = "Same";
}
