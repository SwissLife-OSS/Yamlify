// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class EphemeralContainerV1
{
    [YamlPropertyName("command")]
    public List<string> Command { get; } = [];

    [YamlPropertyName("image")]
    public string Image { get; set; } = null!;

    [YamlPropertyName("lifecycle")]
    public LifecycleV1? Lifecycle { get; set; }

    [YamlPropertyName("livenessProbe")]
    public ProbeV1? LivenessProbe { get; set; }

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("readinessProbe")]
    public ProbeV1? ReadinessProbe { get; set; }

    [YamlPropertyName("startupProbe")]
    public ProbeV1? StartupProbe { get; set; }

    [YamlPropertyName("stdinOnce")]
    public bool? StdinOnce { get; set; }

    [YamlPropertyName("targetContainerName")]
    public string? TargetContainerName { get; set; }

    [YamlPropertyName("envFrom")]
    public List<EnvFromSourceV1> EnvFrom { get; } = [];

    [YamlPropertyName("stdin")]
    public bool? Stdin { get; set; }

    [YamlPropertyName("workingDir")]
    public string? WorkingDir { get; set; }

    [YamlPropertyName("args")]
    public List<string> Args { get; } = [];

    [YamlPropertyName("ports")]
    public List<ContainerPortV1> Ports { get; } = [];

    [YamlPropertyName("resources")]
    public ResourceRequirementsV1? Resources { get; set; }

    [YamlPropertyName("volumeDevices")]
    public List<VolumeDeviceV1> VolumeDevices { get; } = [];

    [YamlPropertyName("volumeMounts")]
    public List<VolumeMountV1> VolumeMounts { get; } = [];

    [YamlPropertyName("securityContext")]
    public SecurityContextV1? SecurityContext { get; set; }

    [YamlPropertyName("env")]
    public List<EnvVarV1> Env { get; } = [];

    [YamlPropertyName("imagePullPolicy")]
    public string ImagePullPolicy { get; set; } = "IfNotPresent";

    [YamlPropertyName("resizePolicy")]
    public List<ContainerResizePolicyV1> ResizePolicy { get; } = [];

    [YamlPropertyName("restartPolicy")]
    public string? RestartPolicy { get; set; }

    [YamlPropertyName("terminationMessagePolicy")]
    public string? TerminationMessagePolicy { get; set; }

    [YamlPropertyName("terminationMessagePath")]
    public string? TerminationMessagePath { get; set; }

    [YamlPropertyName("tty")]
    public bool? Tty { get; set; }
}
