// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ResourceAttributesV1
{
    [YamlPropertyName("verb")]
    public string? Verb { get; set; }

    [YamlPropertyName("name")]
    public string? Name { get; set; }

    [YamlPropertyName("namespace")]
    public string? Namespace { get; set; }

    [YamlPropertyName("resource")]
    public string? Resource { get; set; }

    [YamlPropertyName("subresource")]
    public string? Subresource { get; set; }

    [YamlPropertyName("version")]
    public string? Version { get; set; }

    [YamlPropertyName("group")]
    public string? Group { get; set; }

    [YamlPropertyName("fieldSelector")]
    public FieldSelectorAttributesV1? FieldSelector { get; set; }

    [YamlPropertyName("labelSelector")]
    public LabelSelectorAttributesV1? LabelSelector { get; set; }
}
