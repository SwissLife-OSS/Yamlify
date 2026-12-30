// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class Build
{
    [YamlPropertyName("context")]
    public string? Context { get; set; }

    [YamlPropertyName("dockerfile")]
    public string? Dockerfile { get; set; }

    [YamlPropertyName("args")]
    public Dictionary<string, string> Args { get; set; } = [];

    [YamlPropertyName("target")]
    public string? Target { get; set; }

    [YamlPropertyName("cache_from")]
    public List<string> CacheFrom { get; set; } = [];

    [YamlPropertyName("labels")]
    public Dictionary<string, string> Labels { get; set; } = [];
}
