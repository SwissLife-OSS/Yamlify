// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

public sealed class Ulimit
{
    [YamlPropertyName("soft")]
    public int? Soft { get; set; }

    [YamlPropertyName("hard")]
    public int? Hard { get; set; }
}
