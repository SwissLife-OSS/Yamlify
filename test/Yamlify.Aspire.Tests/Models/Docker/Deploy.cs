// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;

public sealed class Deploy
{
    [YamlPropertyName("replicas")]
    public int? Replicas { get; set; }

    [YamlPropertyName("mode")]
    public string? Mode { get; set; }

    [YamlPropertyName("resources")]
    public Resources? Resources { get; set; }

    [YamlPropertyName("placement")]
    public Placement? Placement { get; set; }

    [YamlPropertyName("update_config")]
    public UpdateConfig? UpdateConfig { get; set; }

    [YamlPropertyName("restart_policy")]
    public RestartPolicy? RestartPolicy { get; set; }

    [YamlPropertyName("labels")]
    public LabelSpecs? Labels { get; set; }
}
