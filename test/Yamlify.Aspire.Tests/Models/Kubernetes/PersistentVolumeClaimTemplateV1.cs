// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PersistentVolumeClaimTemplateV1
{
    [YamlPropertyName("metadata")]
    public ObjectMetaV1 Metadata { get; set; } = new();

    [YamlPropertyName("spec")]
    public PersistentVolumeClaimSpecV1 Spec { get; set; } = new();
}
