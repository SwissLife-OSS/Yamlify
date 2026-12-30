using System.Text;

namespace Yamlify.SourceGenerator;

/// <summary>
/// Mirrors <c>Yamlify.Serialization.YamlKnownNamingPolicy</c>.
/// </summary>
internal enum NamingPolicy
{
    Unspecified = 0,
    CamelCase = 1,
    SnakeCase = 2,
    KebabCase = 3
}

/// <summary>
/// Converts names at compile time in the same way as the naming policies of the library do at run time.
/// </summary>
internal static class NamingPolicyExtensions
{
    public static string Convert(this NamingPolicy policy, string name) => policy switch
    {
        NamingPolicy.CamelCase => ToCamelCase(name),
        NamingPolicy.SnakeCase => ToSeparatedLowerCase(name, '_'),
        NamingPolicy.KebabCase => ToSeparatedLowerCase(name, '-'),
        _ => name
    };

    private static string ToSeparatedLowerCase(string name, char separator)
    {
        var builder = new StringBuilder(name.Length + 4);

        foreach (var character in name)
        {
            if (char.IsUpper(character) && builder.Length > 0)
            {
                builder.Append(separator);
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    private static string ToCamelCase(string name)
    {
        var characters = name.ToCharArray();

        for (var i = 0; i < characters.Length && char.IsUpper(characters[i]); i++)
        {
            var startsNextWord = i > 0 && i + 1 < characters.Length && char.IsLower(characters[i + 1]);

            if (startsNextWord)
            {
                break;
            }

            characters[i] = char.ToLowerInvariant(characters[i]);
        }

        return new string(characters);
    }
}
