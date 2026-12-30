// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class IngressBackendV1
{
    [YamlPropertyName("resource")]
    public TypedLocalObjectReferenceV1 Resource { get; set; } = null!;

    [YamlPropertyName("service")]
    public IngressServiceBackendV1 Service { get; set; } = null!;
}
