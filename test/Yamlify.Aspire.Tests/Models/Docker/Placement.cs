// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;

public sealed class Placement
{
    [YamlPropertyName("constraints")]
    public List<string>? Constraints { get; set; }

    [YamlPropertyName("preferences")]
    public List<Dictionary<string, string>>? Preferences { get; set; }
}
