// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class TypedObjectReferenceV1
{
    [YamlPropertyName("kind")]
    public string Kind { get; set; } = null!;

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("namespace")]
    public string Namespace { get; set; } = null!;

    [YamlPropertyName("apiGroup")]
    public string ApiGroup { get; set; } = null!;
}
