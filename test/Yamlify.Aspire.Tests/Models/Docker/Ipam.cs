// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class Ipam
{
    [YamlPropertyName("driver")]
    public string? Driver { get; set; }

    [YamlPropertyName("config")]
    public List<Dictionary<string, string>> Config { get; set; } = [];

    [YamlPropertyName("options")]
    public Dictionary<string, string> Options { get; set; } = [];
}
