// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class SecurityContextV1
{
    [YamlPropertyName("privileged")]
    public bool? Privileged { get; set; }

    [YamlPropertyName("appArmorProfile")]
    public AppArmorProfileV1? AppArmorProfile { get; set; }

    [YamlPropertyName("seccompProfile")]
    public SeccompProfileV1? SeccompProfile { get; set; }

    [YamlPropertyName("readOnlyRootFilesystem")]
    public bool? ReadOnlyRootFilesystem { get; set; }

    [YamlPropertyName("allowPrivilegeEscalation")]
    public bool? AllowPrivilegeEscalation { get; set; }

    [YamlPropertyName("runAsGroup")]
    public long? RunAsGroup { get; set; }

    [YamlPropertyName("runAsUser")]
    public long? RunAsUser { get; set; }

    [YamlPropertyName("capabilities")]
    public CapabilitiesV1? Capabilities { get; set; }

    [YamlPropertyName("seLinuxOptions")]
    public SeLinuxOptionsV1? SeLinuxOptions { get; set; }

    [YamlPropertyName("windowsOptions")]
    public WindowsSecurityContextOptionsV1? WindowsOptions { get; set; }

    [YamlPropertyName("procMount")]
    public string? ProcMount { get; set; }

    [YamlPropertyName("runAsNonRoot")]
    public bool? RunAsNonRoot { get; set; }
}
