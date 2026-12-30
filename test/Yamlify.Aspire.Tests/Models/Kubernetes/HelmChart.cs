// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HelmChart
{
    [YamlPropertyName("apiVersion")]
    public string ApiVersion { get; set; } = "v2";

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("version")]
    public string Version { get; set; } = null!;

    [YamlPropertyName("kubeVersion")]
    public string? KubeVersion { get; set; }

    [YamlPropertyName("description")]
    public string Description { get; set; } = null!;

    [YamlPropertyName("type")]
    public string? Type { get; set; }

    [YamlPropertyName("keywords")]
    public List<string> Keywords { get; set; } = [];

    [YamlPropertyName("home")]
    public string? Home { get; set; }

    [YamlPropertyName("sources")]
    public List<string> Sources { get; set; } = [];

    [YamlPropertyName("dependencies")]
    public List<HelmChartDependency> Dependencies { get; set; } = [];

    [YamlPropertyName("maintainers")]
    public List<HelmChartMaintainer> Maintainers { get; set; } = [];

    [YamlPropertyName("icon")]
    public string? Icon { get; set; }

    [YamlPropertyName("appVersion")]
    public string AppVersion { get; set; } = null!;

    [YamlPropertyName("deprecated")]
    public bool? Deprecated { get; set; } = false;

    [YamlPropertyName("annotations")]
    public Dictionary<string, string> Annotations { get; set; } = [];
}
