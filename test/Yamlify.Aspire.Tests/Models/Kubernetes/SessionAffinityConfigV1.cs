// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class SessionAffinityConfigV1
{
    [YamlPropertyName("clientIP")]
    public ClientIPConfigV1 ClientIp { get; set; } = new();
}
