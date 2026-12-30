// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using Aspire.Hosting.Docker.Resources.ComposeNodes;
using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources;

public sealed class ComposeFile
{
    [YamlPropertyName("name")]
    public string? Name { get; set; }

    [YamlPropertyName("version")]
    public string? Version { get; set; }

    [YamlPropertyName("services")]
    public Dictionary<string, Service> Services { get; set; } = [];

    [YamlPropertyName("networks")]
    public Dictionary<string, Network> Networks { get; set; } = [];

    [YamlPropertyName("volumes")]
    public Dictionary<string, Volume> Volumes { get; set; } = [];

    [YamlPropertyName("secrets")]
    public Dictionary<string, Secret> Secrets { get; set; } = [];

    [YamlPropertyName("configs")]
    public Dictionary<string, Config> Configs { get; set; } = [];

    [YamlPropertyName("extensions")]
    public Dictionary<string, YamlValue> Extensions { get; set; } = [];

    public ComposeFile AddNetwork(Network network)
    {
        Networks[network.Name] = network;
        return this;
    }

    public ComposeFile AddService(Service service)
    {
        Services[service.Name] = service;
        return this;
    }

    public ComposeFile AddVolume(Volume volume)
    {
        Volumes[volume.Name] = volume;
        return this;
    }

    public ComposeFile AddConfig(Config config)
    {
        Configs[config.Name] = config;
        return this;
    }

    public string ToYaml(string lineEndings = "\n")
    {
        var options = new YamlSerializerOptions(ComposeYamlContext.Default.Options) { NewLine = lineEndings };

        return YamlSerializer.Serialize(this, ComposeYamlContext.Default.ComposeFile, options);
    }
}
