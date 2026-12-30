// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ServiceSpecV1
{
    [YamlPropertyName("clusterIP")]
    public string? ClusterIp { get; set; }

    [YamlPropertyName("loadBalancerIP")]
    public string? LoadBalancerIp { get; set; }

    [YamlPropertyName("externalName")]
    public string? ExternalName { get; set; }

    [YamlPropertyName("type")]
    public string Type { get; set; } = "ClusterIP";

    [YamlPropertyName("sessionAffinityConfig")]
    public SessionAffinityConfigV1? SessionAffinityConfig { get; set; }

    [YamlPropertyName("trafficDistribution")]
    public string? TrafficDistribution { get; set; }

    [YamlPropertyName("selector")]
    public Dictionary<string, string> Selector { get; set; } = [];

    [YamlPropertyName("allocateLoadBalancerNodePorts")]
    public bool? AllocateLoadBalancerNodePorts { get; set; }

    [YamlPropertyName("clusterIPs")]
    public List<string> ClusterIPs { get; } = [];

    [YamlPropertyName("externalIPs")]
    public List<string> ExternalIPs { get; } = [];

    [YamlPropertyName("ipFamilies")]
    public List<string> IpFamilies { get; } = [];

    [YamlPropertyName("loadBalancerClass")]
    public string? LoadBalancerClass { get; set; }

    [YamlPropertyName("loadBalancerSourceRanges")]
    public List<string> LoadBalancerSourceRanges { get; } = [];

    [YamlPropertyName("ports")]
    public List<ServicePortV1> Ports { get; } = [];

    [YamlPropertyName("publishNotReadyAddresses")]
    public bool? PublishNotReadyAddresses { get; set; }

    [YamlPropertyName("healthCheckNodePort")]
    public int? HealthCheckNodePort { get; set; }

    [YamlPropertyName("externalTrafficPolicy")]
    public string? ExternalTrafficPolicy { get; set; }

    [YamlPropertyName("internalTrafficPolicy")]
    public string? InternalTrafficPolicy { get; set; }

    [YamlPropertyName("ipFamilyPolicy")]
    public string? IpFamilyPolicy { get; set; }

    [YamlPropertyName("sessionAffinity")]
    public string? SessionAffinity { get; set; }
}
