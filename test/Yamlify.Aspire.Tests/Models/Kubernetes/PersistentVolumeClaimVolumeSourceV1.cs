// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class PersistentVolumeClaimVolumeSourceV1
{
    [YamlPropertyName("claimName")]
    public string ClaimName { get; set; } = null!;

    [YamlPropertyName("readOnly")]
    public bool? ReadOnly { get; set; }
}
