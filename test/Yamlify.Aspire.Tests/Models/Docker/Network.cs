// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ComposeNodes;

public sealed class Network : NamedComposeMember
{
    [YamlPropertyName("driver")]
    public string? Driver { get; set; }

    [YamlPropertyName("driver_opts")]
    public Dictionary<string, string> DriverOpts { get; set; } = [];

    [YamlPropertyName("external")]
    public bool? External { get; set; }

    [YamlPropertyName("name")]
    public string? NetworkName { get; set; }

    [YamlPropertyName("labels")]
    public Dictionary<string, string> Labels { get; set; } = [];

    [YamlPropertyName("ipam")]
    public Ipam? Ipam { get; set; }

    [YamlPropertyName("attachable")]
    public bool? Attachable { get; set; }

    [YamlPropertyName("ingress")]
    public bool? Ingress { get; set; }

    [YamlPropertyName("internal")]
    public bool? Internal { get; set; }
}
