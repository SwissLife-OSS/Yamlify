// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ResourceClaimV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("request")]
    public string Request { get; set; } = null!;
}
