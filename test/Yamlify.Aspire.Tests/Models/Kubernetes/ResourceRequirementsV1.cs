// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ResourceRequirementsV1
{
    [YamlPropertyName("claims")]
    public List<ResourceClaimV1> Claims { get; } = [];

    [YamlPropertyName("limits")]
    public Dictionary<string, string> Limits { get; } = [];

    [YamlPropertyName("requests")]
    public Dictionary<string, string> Requests { get; } = [];
}
