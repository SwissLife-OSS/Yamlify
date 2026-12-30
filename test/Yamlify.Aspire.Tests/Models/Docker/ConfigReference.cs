// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class ConfigReference
{
    [YamlPropertyName("source")]
    public string? Source { get; set; }

    [YamlPropertyName("target")]
    public string? Target { get; set; }

    [YamlPropertyName("uid")]
    public string? Uid { get; set; }

    [YamlPropertyName("gid")]
    public string? Gid { get; set; }

    [YamlPropertyName("mode")]
    [YamlConverter(typeof(UnixFileModeYamlConverter))]
    public UnixFileMode? Mode { get; set; }
}
