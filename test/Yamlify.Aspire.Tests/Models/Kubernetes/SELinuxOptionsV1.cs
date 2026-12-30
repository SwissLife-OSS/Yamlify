// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class SeLinuxOptionsV1
{
    [YamlPropertyName("role")]
    public string Role { get; set; } = null!;

    [YamlPropertyName("type")]
    public string Type { get; set; } = null!;

    [YamlPropertyName("level")]
    public string Level { get; set; } = null!;

    [YamlPropertyName("user")]
    public string User { get; set; } = null!;
}
