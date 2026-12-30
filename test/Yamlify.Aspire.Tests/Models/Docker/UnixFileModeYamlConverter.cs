using Yamlify;
using Yamlify.Serialization;

namespace Aspire.Hosting.Docker.Resources.ServiceNodes;

/// <summary>
/// Writes a file mode in the octal notation of Docker Compose, for example <c>0644</c>.
/// </summary>
internal sealed class UnixFileModeYamlConverter : YamlConverter<UnixFileMode>
{
    public override UnixFileMode Read(ref Utf8YamlReader reader, YamlSerializerOptions options)
    {
        var mode = (UnixFileMode)Convert.ToInt32(reader.GetString(), 8);
        reader.Read();

        return mode;
    }

    public override void Write(Utf8YamlWriter writer, UnixFileMode value, YamlSerializerOptions options)
        => writer.WriteString("0" + Convert.ToString((int)value, 8), ScalarStyle.Verbatim);
}
