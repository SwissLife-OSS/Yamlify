// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

public sealed class ClusterRoleBinding() : BaseKubernetesResource("rbac.authorization.k8s.io/v1", "ClusterRoleBinding")
{
    [YamlPropertyName("roleRef")]
    public RoleRefV1 RoleRef { get; set; } = new();

    [YamlPropertyName("subjects")]
    public List<SubjectV1> Subjects { get; } = [];
}
