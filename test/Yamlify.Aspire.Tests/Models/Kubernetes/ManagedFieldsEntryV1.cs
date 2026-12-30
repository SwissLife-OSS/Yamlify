// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ManagedFieldsEntryV1
{
    [YamlPropertyName("fieldsV1")]
    public FieldsV1 FieldsV1 { get; set; } = new();

    [YamlPropertyName("fieldsType")]
    public string FieldsType { get; set; } = null!;

    [YamlPropertyName("subresource")]
    public string Subresource { get; set; } = null!;

    [YamlPropertyName("time")]
    public DateTime? Time { get; set; }

    [YamlPropertyName("apiVersion")]
    public string ApiVersion { get; set; } = null!;

    [YamlPropertyName("operation")]
    public string Operation { get; set; } = null!;

    [YamlPropertyName("manager")]
    public string Manager { get; set; } = null!;
}
