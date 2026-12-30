// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class StatefulSetPersistentVolumeClaimRetentionPolicyV1
{
    [YamlPropertyName("whenDeleted")]
    public string? WhenDeleted { get; set; }

    [YamlPropertyName("whenScaled")]
    public string? WhenScaled { get; set; }
}
