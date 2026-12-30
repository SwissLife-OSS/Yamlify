// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;

public sealed class Resources
{
    [YamlPropertyName("limits")]
    public ResourceSpec? Limits { get; set; }

    [YamlPropertyName("reservations")]
    public ResourceSpec? Reservations { get; set; }
}
