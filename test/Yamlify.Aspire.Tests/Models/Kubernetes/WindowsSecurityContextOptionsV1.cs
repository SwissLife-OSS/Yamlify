// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class WindowsSecurityContextOptionsV1
{
    [YamlPropertyName("gmsaCredentialSpec")]
    public string GmsaCredentialSpec { get; set; } = null!;

    [YamlPropertyName("gmsaCredentialSpecName")]
    public string GmsaCredentialSpecName { get; set; } = null!;

    [YamlPropertyName("runAsUserName")]
    public string RunAsUserName { get; set; } = null!;

    [YamlPropertyName("hostProcess")]
    public bool? HostProcess { get; set; } = null!;
}
