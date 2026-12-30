// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class MetricTargetV2
{
    [YamlPropertyName("averageValue")]
    public string AverageValue { get; set; } = null!;

    [YamlPropertyName("type")]
    public string Type { get; set; } = null!;

    [YamlPropertyName("value")]
    public string Value { get; set; } = null!;

    [YamlPropertyName("averageUtilization")]
    public int? AverageUtilization { get; set; } = null!;
}
