// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class StatefulSetSpecV1
{
    [YamlPropertyName("serviceName")]
    public string ServiceName { get; set; } = null!;

    [YamlPropertyName("template")]
    public PodTemplateSpecV1 Template { get; set; } = new();

    [YamlPropertyName("selector")]
    public LabelSelectorV1 Selector { get; set; } = new();

    [YamlPropertyName("minReadySeconds")]
    public int? MinReadySeconds { get; set; }

    [YamlPropertyName("ordinals")]
    public StatefulSetOrdinalsV1? Ordinals { get; set; }

    [YamlPropertyName("replicas")]
    public int? Replicas { get; set; }

    [YamlPropertyName("volumeClaimTemplates")]
    public List<PersistentVolumeClaim> VolumeClaimTemplates { get; } = [];

    [YamlPropertyName("revisionHistoryLimit")]
    public int? RevisionHistoryLimit { get; set; }

    [YamlPropertyName("persistentVolumeClaimRetentionPolicy")]
    public StatefulSetPersistentVolumeClaimRetentionPolicyV1? PersistentVolumeClaimRetentionPolicy { get; set; }

    [YamlPropertyName("podManagementPolicy")]
    public string? PodManagementPolicy { get; set; }

    [YamlPropertyName("updateStrategy")]
    public StatefulSetUpdateStrategyV1? UpdateStrategy { get; set; }
}
