// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HttpGetActionV1
{
    [YamlPropertyName("scheme")]
    public string Scheme { get; set; } = null!;

    [YamlPropertyName("path")]
    public string Path { get; set; } = null!;

    [YamlPropertyName("httpHeaders")]
    public List<HttpHeaderV1> HttpHeaders { get; } = [];

    [YamlPropertyName("host")]
    public string Host { get; set; } = null!;

    [YamlPropertyName("port")]
    public Int32OrStringV1? Port { get; set; }
}
