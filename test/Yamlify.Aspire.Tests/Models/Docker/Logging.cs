// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class Logging
{
    [YamlPropertyName("driver")]
    public string? Driver { get; set; }

    [YamlPropertyName("options")]
    public Dictionary<string, string> Options { get; set; } = [];
}
