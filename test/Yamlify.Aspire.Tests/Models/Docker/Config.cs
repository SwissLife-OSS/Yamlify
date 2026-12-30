// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ComposeNodes;

public sealed class Config : NamedComposeMember
{
    [YamlPropertyName("file")]
    public string? File { get; set; }

    [YamlPropertyName("external")]
    public bool? External { get; set; }

    [YamlPropertyName("content")]
    public string? Content { get; set;}

    [YamlPropertyName("labels")]
    public Dictionary<string, string> Labels { get; set; } = [];
}
