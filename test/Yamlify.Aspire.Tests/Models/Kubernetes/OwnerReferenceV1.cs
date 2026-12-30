// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class OwnerReferenceV1 : BaseKubernetesObject
{
    [YamlPropertyName("uid")]
    public string Uid { get; set; } = null!;

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("blockOwnerDeletion")]
    public bool? BlockOwnerDeletion { get; set; }

    [YamlPropertyName("controller")]
    public bool? Controller { get; set; }
}
