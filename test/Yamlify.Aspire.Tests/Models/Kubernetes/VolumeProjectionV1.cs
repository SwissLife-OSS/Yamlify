// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class VolumeProjectionV1
{
    [YamlPropertyName("configMap")]
    public ConfigMapProjectionV1? ConfigMap { get; set; }

    [YamlPropertyName("downwardAPI")]
    public DownwardApiProjectionV1? DownwardApi { get; set; }

    [YamlPropertyName("secret")]
    public SecretProjectionV1? Secret { get; set; }

    [YamlPropertyName("serviceAccountToken")]
    public ServiceAccountTokenProjectionV1? ServiceAccountToken { get; set; }
}
