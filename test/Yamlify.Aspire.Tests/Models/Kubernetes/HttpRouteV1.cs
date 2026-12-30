// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class HttpRouteV1() : BaseKubernetesResource("gateway.networking.k8s.io/v1", "HTTPRoute")
{
    [YamlPropertyName("spec")]
    public HttpRouteSpecV1 Spec { get; set; } = new();
}

public sealed class HttpRouteSpecV1
{
    [YamlPropertyName("parentRefs")]
    public List<HttpRouteParentRefV1> ParentRefs { get; } = [];

    [YamlPropertyName("hostnames")]
    public List<string> Hostnames { get; } = [];

    [YamlPropertyName("rules")]
    public List<HttpRouteRuleV1> Rules { get; } = [];
}

public sealed class HttpRouteParentRefV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;
}

public sealed class HttpRouteRuleV1
{
    [YamlPropertyName("matches")]
    public List<HttpRouteMatchV1> Matches { get; } = [];

    [YamlPropertyName("backendRefs")]
    public List<HttpRouteBackendRefV1> BackendRefs { get; } = [];
}

public sealed class HttpRouteMatchV1
{
    [YamlPropertyName("path")]
    public HttpRoutePathMatchV1? Path { get; set; }

    [YamlPropertyName("headers")]
    public List<HttpRouteHeaderMatchV1> Headers { get; } = [];
}

public sealed class HttpRoutePathMatchV1
{
    [YamlPropertyName("type")]
    public string Type { get; set; } = "PathPrefix";

    [YamlPropertyName("value")]
    public string Value { get; set; } = null!;
}

public sealed class HttpRouteHeaderMatchV1
{
    [YamlPropertyName("type")]
    public string Type { get; set; } = "Exact";

    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("value")]
    public string Value { get; set; } = null!;
}

public sealed class HttpRouteBackendRefV1
{
    [YamlPropertyName("name")]
    public string Name { get; set; } = null!;

    [YamlPropertyName("port")]
    public int Port { get; set; }
}
