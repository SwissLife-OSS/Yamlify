// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HelmChartDependency
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("version")]
    public string Version { get; set; } = null!;

    [YamlPropertyName("repository")]
    public string Repository { get; set; } = null!;

    [YamlPropertyName("condition")]
    public string Condition { get; set; } = null!;

    [YamlPropertyName("tags")]
    public List<string> Tags { get; set; } = [];

    [YamlPropertyName("import-values")]
    public List<string> ImportValues { get; set; } = [];

    [YamlPropertyName("alias")]
    public string Alias { get; set; } = null!;
}
