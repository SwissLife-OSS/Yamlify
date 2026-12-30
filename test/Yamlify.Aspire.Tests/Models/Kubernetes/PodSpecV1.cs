// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PodSpecV1
{
    [YamlPropertyName("hostIPC")]
    public bool? HostIpc { get; set; }

    [YamlPropertyName("hostPID")]
    public bool? HostPid { get; set; }

    [YamlPropertyName("setHostnameAsFQDN")]
    public bool? SetHostnameAsFqdn { get; set; }

    [YamlPropertyName("overhead")]
    public Dictionary<string, string> Overhead { get; } = [];

    [YamlPropertyName("hostname")]
    public string? Hostname { get; set; } = null!;

    [YamlPropertyName("nodeName")]
    public string? NodeName { get; set; } = null!;

    [YamlPropertyName("priorityClassName")]
    public string? PriorityClassName { get; set; } = null!;

    [YamlPropertyName("runtimeClassName")]
    public string? RuntimeClassName { get; set; } = null!;

    [YamlPropertyName("schedulerName")]
    public string? SchedulerName { get; set; } = null!;

    [YamlPropertyName("serviceAccountName")]
    public string? ServiceAccountName { get; set; } = null!;

    [YamlPropertyName("shareProcessNamespace")]
    public bool? ShareProcessNamespace { get; set; }

    [YamlPropertyName("dnsConfig")]
    public PodDnsConfigV1? DnsConfig { get; set; }

    [YamlPropertyName("hostNetwork")]
    public bool? HostNetwork { get; set; }

    [YamlPropertyName("automountServiceAccountToken")]
    public bool? AutomountServiceAccountToken { get; set; }

    [YamlPropertyName("subdomain")]
    public string? Subdomain { get; set; } = null!;

    [YamlPropertyName("nodeSelector")]
    public Dictionary<string, string> NodeSelector { get; } = [];

    [YamlPropertyName("activeDeadlineSeconds")]
    public long? ActiveDeadlineSeconds { get; set; }

    [YamlPropertyName("containers")]
    public List<ContainerV1> Containers { get; } = [];

    [YamlPropertyName("enableServiceLinks")]
    public bool? EnableServiceLinks { get; set; }

    [YamlPropertyName("ephemeralContainers")]
    public List<EphemeralContainerV1> EphemeralContainers { get; } = [];

    [YamlPropertyName("hostAliases")]
    public List<HostAliasV1> HostAliases { get; } = [];

    [YamlPropertyName("hostUsers")]
    public bool? HostUsers { get; set; }

    [YamlPropertyName("imagePullSecrets")]
    public List<LocalObjectReferenceV1> ImagePullSecrets { get; } = [];

    [YamlPropertyName("initContainers")]
    public List<ContainerV1> InitContainers { get; } = [];

    [YamlPropertyName("os")]
    public PodOsv1? Os { get; set; }

    [YamlPropertyName("readinessGates")]
    public List<PodReadinessGateV1> ReadinessGates { get; } = [];

    [YamlPropertyName("resourceClaims")]
    public List<PodResourceClaimV1> ResourceClaims { get; } = [];

    [YamlPropertyName("schedulingGates")]
    public List<PodSchedulingGateV1> SchedulingGates { get; } = [];

    [YamlPropertyName("terminationGracePeriodSeconds")]
    public long? TerminationGracePeriodSeconds { get; set; }

    [YamlPropertyName("tolerations")]
    public List<TolerationV1> Tolerations { get; } = [];

    [YamlPropertyName("topologySpreadConstraints")]
    public List<TopologySpreadConstraintV1> TopologySpreadConstraints { get; } = [];

    [YamlPropertyName("volumes")]
    public List<VolumeV1> Volumes { get; } = [];

    [YamlPropertyName("securityContext")]
    public PodSecurityContextV1? SecurityContext { get; set; }

    [YamlPropertyName("serviceAccount")]
    public string? ServiceAccount { get; set; } = null!;

    [YamlPropertyName("affinity")]
    public AffinityV1? Affinity { get; set; }

    [YamlPropertyName("dnsPolicy")]
    public string? DnsPolicy { get; set; } = null!;

    [YamlPropertyName("preemptionPolicy")]
    public string? PreemptionPolicy { get; set; } = null!;

    [YamlPropertyName("priority")]
    public int? Priority { get; set; }

    [YamlPropertyName("restartPolicy")]
    public string? RestartPolicy { get; set; } = null!;
}
