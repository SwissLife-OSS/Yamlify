// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;

public sealed class ResourceSpec
{
    [YamlPropertyName("cpus")]
    public string? Cpus { get; set; }

    [YamlPropertyName("memory")]
    public string? Memory { get; set; }
}
