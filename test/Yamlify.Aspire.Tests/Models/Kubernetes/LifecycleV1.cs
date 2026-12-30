// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class LifecycleV1
{
    [YamlPropertyName("preStop")]
    public LifecycleHandlerV1 PreStop { get; set; } = null!;

    [YamlPropertyName("postStart")]
    public LifecycleHandlerV1 PostStart { get; set; } = null!;
}
