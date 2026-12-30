// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class FsGroupStrategyOptionsV1Beta1
{
    [YamlPropertyName("rule")]
    public string Rule { get; set; } = null!;

    [YamlPropertyName("ranges")]
    public List<IdRangeV1Beta1> Ranges { get; } = [];
}
