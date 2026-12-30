// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class CrossVersionObjectReferenceV2() : BaseKubernetesObject("v2", "ObjectReference")
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;
}
