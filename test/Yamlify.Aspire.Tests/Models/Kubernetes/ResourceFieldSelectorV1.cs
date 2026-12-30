// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ResourceFieldSelectorV1
{
    [YamlPropertyName("containerName")]
    public string ContainerName { get; set; } = null!;

    [YamlPropertyName("resource")]
    public string Resource { get; set; } = null!;

    [YamlPropertyName("divisor")]
    public string Divisor { get; set; } = null!;
}
