// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ContainerResizePolicyV1
{
    [YamlPropertyName("resourceName")]
    public string ResourceName { get; set; } = null!;

    [YamlPropertyName("restartPolicy")]
    public string RestartPolicy { get; set; } = null!;
}
