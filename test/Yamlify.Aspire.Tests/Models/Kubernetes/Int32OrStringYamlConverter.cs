using Yamlify;
using Yamlify.Serialization;

namespace Aspire.Hosting.Kubernetes.Resources;

internal sealed class Int32OrStringYamlConverter : YamlConverter<Int32OrStringV1>
{
    public override Int32OrStringV1? Read(ref Utf8YamlReader reader, YamlSerializerOptions options)
    {
        var value = reader.GetString();
        reader.Read();

        return string.IsNullOrEmpty(value) ? null : new Int32OrStringV1(value);
    }

    public override void Write(Utf8YamlWriter writer, Int32OrStringV1 value, YamlSerializerOptions options)
    {
        if (value.Number is { } number)
        {
            writer.WriteNumber(number);
        }
        else
        {
            writer.WriteString(value.Text ?? "");
        }
    }
}
