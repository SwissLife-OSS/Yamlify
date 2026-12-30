// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class VolumeMountV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("mountPath")]
    public string MountPath { get; set; } = null!;

    [YamlPropertyName("subPath")]
    public string SubPath { get; set; } = null!;

    [YamlPropertyName("mountPropagation")]
    public string? MountPropagation { get; set; }

    [YamlPropertyName("subPathExpr")]
    public string? SubPathExpr { get; set; }

    [YamlPropertyName("readOnly")]
    public bool? ReadOnly { get; set; }

    [YamlPropertyName("recursiveReadOnly")]
    public string? RecursiveReadOnly { get; set; }
}
