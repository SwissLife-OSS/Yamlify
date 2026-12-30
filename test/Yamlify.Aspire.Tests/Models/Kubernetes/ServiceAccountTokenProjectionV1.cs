// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ServiceAccountTokenProjectionV1
{
    [YamlPropertyName("audience")]
    public string? Audience { get; set; }

    [YamlPropertyName("expirationSeconds")]
    public long? ExpirationSeconds { get; set; }

    [YamlPropertyName("path")]
    public string Path { get; set; } = null!;
}
