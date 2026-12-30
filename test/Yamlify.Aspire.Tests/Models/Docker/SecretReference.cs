// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class SecretReference
{
    [YamlPropertyName("source")]
    public string? Source { get; set; }

    [YamlPropertyName("target")]
    public string? Target { get; set; }

    [YamlPropertyName("uid")]
    public int? Uid { get; set; }

    [YamlPropertyName("gid")]
    public int? Gid { get; set; }

    [YamlPropertyName("mode")]
    public int? Mode { get; set; }
}
