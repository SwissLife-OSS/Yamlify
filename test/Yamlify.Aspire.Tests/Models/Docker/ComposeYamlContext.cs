using Aspire.Hosting.Docker.Resources.ComposeNodes;
using Aspire.Hosting.Docker.Resources.ServiceNodes;
using Aspire.Hosting.Docker.Resources.ServiceNodes.Swarm;
using Yamlify;
using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources;

[YamlSerializable<Build>]
[YamlSerializable<ComposeFile>]
[YamlSerializable<Config>]
[YamlSerializable<ConfigReference>]
[YamlSerializable<Deploy>]
[YamlSerializable<Healthcheck>]
[YamlSerializable<Ipam>]
[YamlSerializable<LabelSpecs>]
[YamlSerializable<Logging>]
[YamlSerializable<Network>]
[YamlSerializable<Placement>]
[YamlSerializable<ResourceSpec>]
[YamlSerializable<ServiceNodes.Swarm.Resources>]
[YamlSerializable<RestartPolicy>]
[YamlSerializable<Secret>]
[YamlSerializable<SecretReference>]
[YamlSerializable<Service>]
[YamlSerializable<ServiceDependency>]
[YamlSerializable<Ulimit>]
[YamlSerializable<UpdateConfig>]
[YamlSerializable<Volume>]
[YamlSourceGenerationOptions(
    PropertyNamingPolicy = YamlKnownNamingPolicy.SnakeCase,
    DefaultScalarStyle = ScalarStyle.DoubleQuoted,
    IndentSequenceItems = true,
    IgnoreNullValues = true,
    IgnoreEmptyCollections = true,
    IgnoreEmptyStrings = true)]
internal sealed partial class ComposeYamlContext : YamlSerializerContext;
