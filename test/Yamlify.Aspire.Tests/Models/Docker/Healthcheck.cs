// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class Healthcheck
{
    [YamlPropertyName("test")]
    public List<string> Test { get; set; } = [];

    [YamlPropertyName("interval")]
    public required string Interval { get; set; }

    [YamlPropertyName("timeout")]
    public required string Timeout { get; set; }

    [YamlPropertyName("retries")]
    public int? Retries { get; set; }

    [YamlPropertyName("start_period")]
    public required string StartPeriod { get; set; }
}
