using System.Text.RegularExpressions;
using Aspire.Hosting.Docker.Resources;
using Aspire.Hosting.Kubernetes.Resources;
using Yamlify.Serialization;

namespace Yamlify.Aspire.Tests;

/// <summary>
/// Reads files that Aspire wrote with YamlDotNet into Aspire's own models and requires Yamlify to write them back
/// character by character.
/// </summary>
public partial class SnapshotTests
{
    private static readonly string SnapshotDirectory = Path.Combine(AppContext.BaseDirectory, "Snapshots");

    public static TheoryData<string> DockerSnapshots => GetSnapshots("Docker");

    public static TheoryData<string> KubernetesSnapshots => GetSnapshots("Kubernetes");

    [Theory]
    [MemberData(nameof(DockerSnapshots))]
    public void DockerComposeFile_RoundTrips(string fileName)
    {
        var expected = ReadSnapshot("Docker", fileName);

        var file = YamlSerializer.Deserialize(expected, ComposeYamlContext.Default.ComposeFile)!;

        Assert.Equal(expected.TrimEnd(), file.ToYaml().TrimEnd());
    }

    [Theory]
    [MemberData(nameof(KubernetesSnapshots))]
    public void KubernetesFile_RoundTrips(string fileName)
    {
        var expected = ReadSnapshot("Kubernetes", fileName);
        var content = expected.StartsWith("---\n") ? expected[4..] : expected;

        // Values that override those of a chart are resolved, so Aspire quotes all strings.
        var isOverride = fileName.StartsWith("KubernetesDeployTests.") && !KindPattern().IsMatch(content);

        var actual = RoundTripKubernetes(QuoteHelmExpressions(content), isOverride ? null : HelmScalarStyle.Select);

        Assert.Equal(content.TrimEnd(), actual.TrimEnd());
    }

    private static string RoundTripKubernetes(string yaml, ScalarStyleSelector? styleSelector)
    {
        var kind = KindPattern().Match(yaml).Groups[1].Value;
        var context = KubernetesYamlContext.Default;

        return kind switch
        {
            "ConfigMap" => RoundTrip(yaml, context.ConfigMap, styleSelector),
            "Deployment" => RoundTrip(yaml, context.Deployment, styleSelector),
            "Gateway" => RoundTrip(yaml, context.GatewayV1, styleSelector),
            "HTTPRoute" => RoundTrip(yaml, context.HttpRouteV1, styleSelector),
            "Ingress" => RoundTrip(yaml, context.Ingress, styleSelector),
            "PersistentVolumeClaim" => RoundTrip(yaml, context.PersistentVolumeClaim, styleSelector),
            "Secret" => RoundTrip(yaml, context.Secret, styleSelector),
            "Service" => RoundTrip(yaml, context.Service, styleSelector),
            "StatefulSet" => RoundTrip(yaml, context.StatefulSet, styleSelector),
            "" when yaml.StartsWith("apiVersion: \"v2\"") => RoundTrip(yaml, context.HelmChart, styleSelector),

            // The values of a chart and custom resources have no fixed schema.
            "" or "Rollout" or "ScaledObject" => RoundTrip(yaml, context.YamlValue, styleSelector),

            _ => throw new InvalidOperationException($"No model is mapped to the kind '{kind}'.")
        };
    }

    private static string RoundTrip<T>(string yaml, YamlTypeInfo<T> typeInfo, ScalarStyleSelector? styleSelector)
    {
        var options = new YamlSerializerOptions(KubernetesYamlContext.Default.Options)
        {
            ScalarStyleSelector = styleSelector
        };

        var value = YamlSerializer.Deserialize(yaml, typeInfo);
        Assert.NotNull(value);

        return YamlSerializer.Serialize(value, typeInfo, options);
    }

    /// <summary>
    /// Chart templates with plain Helm expressions become YAML only when Helm renders them, so the expressions are
    /// quoted for reading.
    /// </summary>
    private static string QuoteHelmExpressions(string yaml)
        => HelmExpressionPattern().Replace(yaml, match => $"'{match.Value.Replace("'", "''")}'");

    private static string ReadSnapshot(string directory, string fileName)
        => File.ReadAllText(Path.Combine(SnapshotDirectory, directory, fileName)).ReplaceLineEndings("\n");

    private static TheoryData<string> GetSnapshots(string directory)
        => [.. Directory.EnumerateFiles(Path.Combine(SnapshotDirectory, directory)).Select(f => Path.GetFileName(f)).Order()];

    [GeneratedRegex("^kind: \"?([^\"\n]+)", RegexOptions.Multiline)]
    private static partial Regex KindPattern();

    [GeneratedRegex(@"(?<=^[^\n""]*(: |- ))\{\{.*\}\}$", RegexOptions.Multiline)]
    private static partial Regex HelmExpressionPattern();
}
