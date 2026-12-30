// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ObjectMetaV1
{
    [YamlPropertyName("uid")]
    public string Uid { get; set; } = null!;

    [YamlPropertyName("generateName")]
    public string GenerateName { get; set; } = null!;

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("namespace")]
    public string Namespace { get; set; } = null!;

    [YamlPropertyName("selfLink")]
    public string SelfLink { get; set; } = null!;

    [YamlPropertyName("generation")]
    public long? Generation { get; set; }

    [YamlPropertyName("resourceVersion")]
    public string ResourceVersion { get; set; } = null!;

    [YamlPropertyName("creationTimestamp")]
    public DateTime? CreationTimestamp { get; set; }

    [YamlPropertyName("deletionTimestamp")]
    public DateTime? DeletionTimestamp { get; set; }

    [YamlPropertyName("annotations")]
    public Dictionary<string, string> Annotations { get; } = [];

    [YamlPropertyName("deletionGracePeriodSeconds")]
    public long? DeletionGracePeriodSeconds { get; set; }

    [YamlPropertyName("finalizers")]
    public List<string> Finalizers { get; } = [];

    [YamlPropertyName("labels")]
    public Dictionary<string, string> Labels { get; set; } = [];

    [YamlPropertyName("managedFields")]
    public List<ManagedFieldsEntryV1> ManagedFields { get; } = [];

    [YamlPropertyName("ownerReferences")]
    public List<OwnerReferenceV1> OwnerReferences { get; } = [];
}
