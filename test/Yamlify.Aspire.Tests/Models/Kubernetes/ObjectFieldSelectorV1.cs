// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ObjectFieldSelectorV1
{
    [YamlPropertyName("fieldPath")]
    public string FieldPath { get; set; } = null!;

    [YamlPropertyName("apiVersion")]
    public string ApiVersion { get; set; } = null!;
}
