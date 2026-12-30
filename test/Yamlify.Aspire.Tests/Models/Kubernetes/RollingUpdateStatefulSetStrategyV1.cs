// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class RollingUpdateStatefulSetStrategyV1
{
    [YamlPropertyName("maxUnavailable")]
    public int? MaxUnavailable { get; set; }

    [YamlPropertyName("partition")]
    public int? Partition { get; set; }
}
