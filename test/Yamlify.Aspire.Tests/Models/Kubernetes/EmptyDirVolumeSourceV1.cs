// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class EmptyDirVolumeSourceV1
{
    [YamlPropertyName("medium")]
    public string? Medium { get; set; }

    [YamlPropertyName("sizeLimit")]
    public string? SizeLimit { get; set; }
}
