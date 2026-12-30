// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;

public sealed class RestartPolicy
{
    [YamlPropertyName("condition")]
    public string? Condition { get; set; }

    [YamlPropertyName("delay")]
    public string? Delay { get; set; }

    [YamlPropertyName("max_attempts")]
    public int? MaxAttempts { get; set; }

    [YamlPropertyName("window")]
    public string? Window { get; set; }
}
