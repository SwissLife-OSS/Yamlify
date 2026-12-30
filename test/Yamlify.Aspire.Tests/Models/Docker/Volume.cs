// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Aspire.Hosting.Docker.Resources.ComposeNodes;
using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class Volume : NamedComposeMember
{
    [YamlPropertyName("type")]
    public string? Type { get; set; }

    [YamlPropertyName("target")]
    public string? Target { get; set; }

    [YamlPropertyName("source")]
    public string? Source { get; set; }

    [YamlPropertyName("read_only")]
    public bool? ReadOnly { get; set; }

    [YamlPropertyName("driver")]
    public string? Driver { get; set; }

    [YamlPropertyName("driver_opts")]
    public Dictionary<string, string> DriverOpts { get; set; } = [];

    [YamlPropertyName("external")]
    public bool? External { get; set; }

    [YamlPropertyName("labels")]
    public Dictionary<string, string> Labels { get; set; } = [];
}
