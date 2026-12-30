// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PodSecurityContextV1
{
    [YamlPropertyName("appArmorProfile")]
    public AppArmorProfileV1? AppArmorProfile { get; set; }

    [YamlPropertyName("seccompProfile")]
    public SeccompProfileV1? SeccompProfile { get; set; }

    [YamlPropertyName("fsGroup")]
    public long? FsGroup { get; set; }

    [YamlPropertyName("runAsGroup")]
    public long? RunAsGroup { get; set; }

    [YamlPropertyName("runAsUser")]
    public long? RunAsUser { get; set; }

    [YamlPropertyName("seLinuxOptions")]
    public SeLinuxOptionsV1? SeLinuxOptions { get; set; }

    [YamlPropertyName("supplementalGroups")]
    public List<long> SupplementalGroups { get; } = [];

    [YamlPropertyName("sysctls")]
    public List<SysctlV1> Sysctls { get; } = [];

    [YamlPropertyName("windowsOptions")]
    public WindowsSecurityContextOptionsV1? WindowsOptions { get; set; }

    [YamlPropertyName("runAsNonRoot")]
    public bool? RunAsNonRoot { get; set; }

    [YamlPropertyName("fsGroupChangePolicy")]
    public string FsGroupChangePolicy { get; set; } = null!;

    [YamlPropertyName("supplementalGroupsPolicy")]
    public string SupplementalGroupsPolicy { get; set; } = null!;
}
