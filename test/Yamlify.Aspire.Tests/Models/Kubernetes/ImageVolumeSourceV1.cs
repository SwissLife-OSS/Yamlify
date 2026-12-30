// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ImageVolumeSourceV1
{
    [YamlPropertyName("reference")]
    public string Reference { get; set; } = null!;

    [YamlPropertyName("pullPolicy")]
    public string PullPolicy { get; set; } = null!;
}
