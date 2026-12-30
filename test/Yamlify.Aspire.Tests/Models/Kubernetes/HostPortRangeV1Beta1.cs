// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HostPortRangeV1Beta1
{
    [YamlPropertyName("min")]
    public int Min { get; set; } = 0;

    [YamlPropertyName("max")]
    public int Max { get; set; } = 1;
}
