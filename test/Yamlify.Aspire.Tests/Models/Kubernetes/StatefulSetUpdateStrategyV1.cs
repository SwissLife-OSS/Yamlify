// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class StatefulSetUpdateStrategyV1
{
    [YamlPropertyName("rollingUpdate")]
    public RollingUpdateStatefulSetStrategyV1? RollingUpdate { get; set; }

    [YamlPropertyName("type")]
    public string Type { get; set; } = "RollingUpdate";
}
