// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class EnvVarSourceV1
{
    [YamlPropertyName("configMapKeyRef")]
    public ConfigMapKeySelectorV1? ConfigMapKeyRef { get; set; }

    [YamlPropertyName("fieldRef")]
    public ObjectFieldSelectorV1? FieldRef { get; set; }

    [YamlPropertyName("fileKeyRef")]
    public FileKeySelectorV1? FileKeyRef { get; set; }

    [YamlPropertyName("resourceFieldRef")]
    public ResourceFieldSelectorV1? ResourceFieldRef { get; set; }

    [YamlPropertyName("secretKeyRef")]
    public SecretKeySelectorV1? SecretKeyRef { get; set; }
}
