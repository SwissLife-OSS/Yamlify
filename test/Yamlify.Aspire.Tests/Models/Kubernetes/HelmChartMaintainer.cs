// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HelmChartMaintainer
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("email")]
    public string Email { get; set; } = null!;

    [YamlPropertyName("url")]
    public string Url { get; set; } = null!;
}
