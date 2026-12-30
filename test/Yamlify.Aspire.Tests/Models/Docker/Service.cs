// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;
using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ComposeNodes;

public sealed class Service : NamedComposeMember
{
    [YamlPropertyName("image")]
    public string? Image { get; set; }

    [YamlPropertyName("pull_policy")]
    public string? PullPolicy { get; set; }

    [YamlPropertyName("container_name")]
    public string? ContainerName { get; set; }

    [YamlPropertyName("build")]
    public Build? Build { get; set; }

    [YamlPropertyName("command")]
    public List<string> Command { get; set; } = [];

    [YamlPropertyName("entrypoint")]
    public List<string> Entrypoint { get; set; } = [];

    [YamlPropertyName("environment")]
    public Dictionary<string, string> Environment { get; set; } = [];

    [YamlPropertyName("env_file")]
    public List<string> EnvFile { get; set; } = [];

    [YamlPropertyName("working_dir")]
    public string? WorkingDir { get; set; }

    [YamlPropertyName("ports")]
    public List<string> Ports { get; set; } = [];

    [YamlPropertyName("expose")]
    public List<string> Expose { get; set; } = [];

    [YamlPropertyName("volumes")]
    public List<Volume> Volumes { get; set; } = [];

    [YamlPropertyName("depends_on")]
    public Dictionary<string, ServiceDependency> DependsOn { get; set; } = [];

    [YamlPropertyName("user")]
    public string? User { get; set; }

    [YamlPropertyName("networks")]
    public List<string> Networks { get; set; } = [];

    [YamlPropertyName("restart")]
    public string? Restart { get; set; }

    [YamlPropertyName("deploy")]
    public Deploy? Deploy { get; set; }

    [YamlPropertyName("healthcheck")]
    public Healthcheck? Healthcheck { get; set; }

    [YamlPropertyName("logging")]
    public Logging? Logging { get; set; }

    [YamlPropertyName("labels")]
    public Dictionary<string, string> Labels { get; set; } = [];

    [YamlPropertyName("domainname")]
    public string? DomainName { get; set; }

    [YamlPropertyName("hostname")]
    public string? Hostname { get; set; }

    [YamlPropertyName("isolation")]
    public string? Isolation { get; set; }

    [YamlPropertyName("ipc")]
    public string? Ipc { get; set; }

    [YamlPropertyName("shm_size")]
    public string? ShmSize { get; set; }

    [YamlPropertyName("mac_address")]
    public string? MacAddress { get; set; }

    [YamlPropertyName("pid")]
    public string? Pid { get; set; }

    [YamlPropertyName("privileged")]
    public bool? Privileged { get; set; }

    [YamlPropertyName("cap_add")]
    public List<string> CapAdd { get; set; } = [];

    [YamlPropertyName("cap_drop")]
    public List<string> CapDrop { get; set; } = [];

    [YamlPropertyName("cgroup_parent")]
    public string? CgroupParent { get; set; }

    [YamlPropertyName("devices")]
    public List<string> Devices { get; set; } = [];

    [YamlPropertyName("dns")]
    public List<string> Dns { get; set; } = [];

    [YamlPropertyName("dns_search")]
    public List<string> DnsSearch { get; set; } = [];

    [YamlPropertyName("extra_hosts")]
    public Dictionary<string, string> ExtraHosts { get; set; } = [];

    [YamlPropertyName("group_add")]
    public List<string> GroupAdd { get; set; } = [];

    [YamlPropertyName("init")]
    public bool? Init { get; set; }

    [YamlPropertyName("links")]
    public List<string> Links { get; set; } = [];

    [YamlPropertyName("external_links")]
    public List<string> ExternalLinks { get; set; } = [];

    [YamlPropertyName("network_mode")]
    public string? NetworkMode { get; set; }

    [YamlPropertyName("profiles")]
    public List<string> Profiles { get; set; } = [];

    [YamlPropertyName("read_only")]
    public bool? ReadOnly { get; set; }

    [YamlPropertyName("security_opt")]
    public List<string> SecurityOpt { get; set; } = [];

    [YamlPropertyName("secrets")]
    public List<SecretReference> Secrets { get; set; } = [];

    [YamlPropertyName("configs")]
    public List<ConfigReference> Configs { get; set; } = [];

    [YamlPropertyName("stop_grace_period")]
    public string? StopGracePeriod { get; set; }

    [YamlPropertyName("stop_signal")]
    public string? StopSignal { get; set; }

    [YamlPropertyName("sysctls")]
    public Dictionary<string, string> Sysctls { get; set; } = [];

    [YamlPropertyName("tmpfs")]
    public List<string> Tmpfs { get; set; } = [];

    [YamlPropertyName("stdin_open")]
    public bool? StdinOpen { get; set; }

    [YamlPropertyName("tty")]
    public bool? Tty { get; set; }

    [YamlPropertyName("ulimits")]
    public Dictionary<string, Ulimit> Ulimits { get; set; } = [];

    public Service AddVolume(Volume volume)
    {
        Volumes.Add(volume);
        return this;
    }

    public Service AddVolumes(IEnumerable<Volume> volumes)
    {
        Volumes.AddRange(volumes);
        return this;
    }

    public Service AddEnvironmentalVariable(string key, string? value)
    {
        Environment[key] = value ?? string.Empty;

        return this;
    }

    public Service AddConfig(ConfigReference config)
    {
        Configs.Add(config);
        return this;
    }
}
