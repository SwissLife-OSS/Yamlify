// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PolicyRuleV1
{
    [YamlPropertyName("apiGroups")]
    public List<string> ApiGroups { get; } = [];

    [YamlPropertyName("nonResourceURLs")]
    public List<string> NonResourceUrLs { get; } = [];

    [YamlPropertyName("resourceNames")]
    public List<string> ResourceNames { get; } = [];

    [YamlPropertyName("resources")]
    public List<string> Resources { get; } = [];

    [YamlPropertyName("verbs")]
    public List<string> Verbs { get; } = [];
}
