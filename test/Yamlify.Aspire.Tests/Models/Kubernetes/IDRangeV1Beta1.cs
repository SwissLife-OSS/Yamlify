// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class IdRangeV1Beta1
{
    [YamlPropertyName("min")]
    public long Min { get; set; }

    [YamlPropertyName("max")]
    public long Max { get; set; }
}
