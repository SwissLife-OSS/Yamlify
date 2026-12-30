// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class GrpcActionV1
{
    [YamlPropertyName("service")]
    public string Service { get; set; } = null!;

    [YamlPropertyName("port")]
    public int Port { get; set; }
}
