// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;

public sealed class UpdateConfig
{
    [YamlPropertyName("parallelism")]
    public int? Parallelism { get; set; }

    [YamlPropertyName("delay")]
    public string? Delay { get; set; }

    [YamlPropertyName("failure_action")]
    public string? FailureAction { get; set; }

    [YamlPropertyName("monitor")]
    public string? Monitor { get; set; }

    [YamlPropertyName("max_failure_ratio")]
    public double? MaxFailureRatio { get; set; }

    [YamlPropertyName("order")]
    public string? Order { get; set; }
}
