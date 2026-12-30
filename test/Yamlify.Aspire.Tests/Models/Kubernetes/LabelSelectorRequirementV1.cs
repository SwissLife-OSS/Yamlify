// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class LabelSelectorRequirementV1
{
    [YamlPropertyName("operator")]
    public string Operator { get; set; } = null!;

    [YamlPropertyName("values")]
    public List<string> Values { get; } = [];

    [YamlPropertyName("key")]
    public string Key { get; set; } = null!;
}
