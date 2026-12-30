// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ObjectReferenceV1 : BaseKubernetesObject
{
    [YamlPropertyName("uid")]
    public string Uid { get; set; } = null!;

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("namespace")]
    public string Namespace { get; set; } = null!;

    [YamlPropertyName("fieldPath")]
    public string FieldPath { get; set; } = null!;

    [YamlPropertyName("resourceVersion")]
    public string ResourceVersion { get; set; } = null!;
}
