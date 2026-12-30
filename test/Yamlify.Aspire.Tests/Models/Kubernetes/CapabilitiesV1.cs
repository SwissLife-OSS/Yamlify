// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class CapabilitiesV1
{
    [YamlPropertyName("add")]
    public List<string> Add { get; } = [];

    [YamlPropertyName("drop")]
    public List<string> Drop { get; } = [];
}
