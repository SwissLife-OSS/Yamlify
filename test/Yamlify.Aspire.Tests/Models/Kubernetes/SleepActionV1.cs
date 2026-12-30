// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class SleepActionV1
{
    [YamlPropertyName("seconds")]
    public long Seconds { get; set; }
}
