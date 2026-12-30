// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class FieldSelectorAttributesV1
{
    [YamlPropertyName("rawSelector")]
    public string RawSelector { get; set; } = null!;

    [YamlPropertyName("requirements")]
    public List<FieldSelectorRequirementV1> Requirements { get; } = [];
}
