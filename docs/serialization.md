# Yamlify Serialization Guide

Comprehensive guide to Yamlify's source-generated serialization features.

> For basic usage, see the main [README](../README.md).  
> For parser internals, see [Architecture](./architecture.md).

## Table of Contents

- [Source Generation](#source-generation)
- [Polymorphic Serialization](#polymorphic-serialization)
- [Sibling Discrimination](#sibling-discrimination)
- [Serialization Options](#serialization-options)
- [Property Attributes](#property-attributes)
- [Free-Form Content](#free-form-content)
- [Reading Rules](#reading-rules)
- [Custom Converters](#custom-converters)
- [Diagnostics](#diagnostics)

---

## Source Generation

Yamlify uses C# source generators to create type-safe serialization code at compile time. No reflection is used at runtime, so it works with Native AOT and trimming.

### Basic Setup

```csharp
using Yamlify.Serialization;

// Define your types
public class Person
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
}

// Register types in a serializer context
[YamlSerializable(typeof(Person))]
public partial class MySerializerContext : YamlSerializerContext { }
```

### Using the Context

```csharp
// Option A: Explicit context (recommended for libraries)
var yaml = YamlSerializer.Serialize(person, MySerializerContext.Default.Person);
var result = YamlSerializer.Deserialize(yaml, MySerializerContext.Default.Person);

// Option B: Default resolver (convenient for applications)
YamlSerializerOptions.Default.TypeInfoResolver = MySerializerContext.Default;
var yaml = YamlSerializer.Serialize(person);
var result = YamlSerializer.Deserialize<Person>(yaml);
```

### Collections Without a Setter

Items are added to the existing collection if a property has no setter, replacing those it contained:

```csharp
public List<string> Tags { get; } = [];
```

---

## Polymorphic Serialization

Yamlify supports serializing and deserializing polymorphic type hierarchies using type discriminators.

### Attribute-Based Polymorphism

Use `[YamlPolymorphic]` and `[YamlDerivedType]` attributes on the base type:

```csharp
[YamlPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[YamlDerivedType(typeof(Dog), "dog")]
[YamlDerivedType(typeof(Cat), "cat")]
[YamlDerivedType(typeof(Bird), "bird")]
public abstract class Animal
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
}

public class Dog : Animal
{
    public string Breed { get; set; } = "";
    public bool IsTrained { get; set; }
}

public class Cat : Animal
{
    public bool IsIndoor { get; set; }
}

public class Bird : Animal
{
    public double WingSpan { get; set; }
}
```

Register all types in your context:

```csharp
[YamlSerializable(typeof(Animal))]
[YamlSerializable(typeof(Dog))]
[YamlSerializable(typeof(Cat))]
[YamlSerializable(typeof(Bird))]
public partial class MySerializerContext : YamlSerializerContext { }
```

**Serialization output:**

```yaml
$type: dog
name: Buddy
age: 3
breed: Golden Retriever
is-trained: true
```

### Context-Based Polymorphism

Alternatively, configure polymorphism in the `[YamlSerializable]` attribute:

```csharp
[YamlSerializable(typeof(Animal),
    TypeDiscriminatorPropertyName = "$type",
    DerivedTypes = new[] { typeof(Dog), typeof(Cat), typeof(Bird) },
    DerivedTypeDiscriminators = new[] { "dog", "cat", "bird" })]
public partial class MySerializerContext : YamlSerializerContext { }
```

### Polymorphic Collections

Collections of base types automatically serialize with discriminators:

```csharp
public class Zoo
{
    public string Name { get; set; } = "";
    public List<Animal>? Animals { get; set; }
}
```

```yaml
name: City Zoo
animals:
  - $type: dog
    name: Buddy
    breed: Labrador
  - $type: cat
    name: Whiskers
    is-indoor: true
  - $type: bird
    name: Tweety
    wing-span: 0.3
```

### Interface Polymorphism

Interfaces work the same way as abstract classes:

```csharp
[YamlPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[YamlDerivedType(typeof(Rectangle), "rectangle")]
[YamlDerivedType(typeof(Circle), "circle")]
public interface IShape
{
    double Area { get; }
}

public class Rectangle : IShape
{
    public double Width { get; set; }
    public double Height { get; set; }
    public double Area => Width * Height;
}

public class Circle : IShape
{
    public double Radius { get; set; }
    public double Area => Math.PI * Radius * Radius;
}
```

---

## Sibling Discrimination

Sibling discrimination allows the type discriminator to be a separate property (sibling) rather than embedded in the polymorphic object itself. This is useful for configurations where the type is determined by an enum or string field.

### Basic Sibling Discrimination

```csharp
public enum ValueType
{
    String,
    Integer,
    Boolean
}

public abstract class ConfigValue
{
    public string? Description { get; set; }
}

public class StringValue : ConfigValue
{
    public string? Value { get; set; }
}

public class IntegerValue : ConfigValue
{
    public int? Value { get; set; }
}

public class BooleanValue : ConfigValue
{
    public bool? Value { get; set; }
}

public class ConfigItem
{
    public string Name { get; set; } = "";
    
    public ValueType Type { get; set; }
    
    [YamlSiblingDiscriminator(nameof(Type))]
    [YamlDiscriminatorMapping(nameof(ValueType.String), typeof(StringValue))]
    [YamlDiscriminatorMapping(nameof(ValueType.Integer), typeof(IntegerValue))]
    [YamlDiscriminatorMapping(nameof(ValueType.Boolean), typeof(BooleanValue))]
    public ConfigValue? Value { get; set; }
}
```

**YAML output:**

```yaml
name: port
type: Integer
value:
  value: 8080
```

### Sibling Discrimination with Dictionaries

Sibling discrimination also works with dictionary values:

```csharp
public class ConfigContainer
{
    public ValueType Type { get; set; }
    
    [YamlSiblingDiscriminator(nameof(Type))]
    [YamlDiscriminatorMapping(nameof(ValueType.String), typeof(StringValue))]
    [YamlDiscriminatorMapping(nameof(ValueType.Integer), typeof(IntegerValue))]
    public Dictionary<string, ConfigValue?>? Overrides { get; set; }
}
```

### How It Works

1. During serialization, the runtime type of the `Value` property determines which derived type converter to use
2. During deserialization, the `Type` property is read first, then used to select the correct derived type for `Value`
3. The sibling discriminator property must appear before the polymorphic property in the YAML (property order matters)

---

## Serialization Options

### Context-Level Options

Configure options at the context level using `[YamlSourceGenerationOptions]`:

```csharp
[YamlSerializable(typeof(MyClass))]
[YamlSourceGenerationOptions(
    IgnoreNullValues = true,
    IgnoreEmptyObjects = true,
    PropertyNamingPolicy = YamlKnownNamingPolicy.KebabCase)]
public partial class MySerializerContext : YamlSerializerContext { }
```

### Runtime Options

Override options at runtime using `YamlSerializerOptions`:

```csharp
var options = new YamlSerializerOptions
{
    PropertyNamingPolicy = YamlNamingPolicy.CamelCase,
    IgnoreNullValues = true,
    WriteIndented = true,
    IndentSize = 2,
    ReferenceHandler = ReferenceHandler.IgnoreCycles
};

var yaml = YamlSerializer.Serialize(obj, context.MyClass, options);
```

### IgnoreNullValues

When enabled, properties with `null` values are omitted from the output:

```csharp
public class Person
{
    public string? Name { get; set; }
    public string? Email { get; set; }  // null - will be omitted
}
```

```yaml
name: John
# email is omitted
```

### IgnoreEmptyObjects

When enabled, nested objects where all nullable properties are `null` are treated as empty and omitted:

```csharp
public class Container
{
    public string? Name { get; set; }
    public Metadata? Metadata { get; set; }
}

public class Metadata
{
    public string? Author { get; set; }
    public string? Version { get; set; }
}

// If Metadata = new Metadata { Author = null, Version = null }
// The entire metadata property is omitted
```

```yaml
name: MyContainer
# metadata is omitted because it's empty
```

**Important:** `IgnoreEmptyObjects` correctly handles polymorphic types. It checks the actual derived type's properties, not just the base type's properties:

```csharp
// This IntegerValue will NOT be incorrectly skipped
var item = new ConfigItem
{
    Type = ValueType.Integer,
    Value = new IntegerValue
    {
        Description = null,  // Base class property is null
        Value = 8080         // Derived class property has value
    }
};
// Output includes value: because IntegerValue.Value is not null
```

Properties that cannot be `null`, such as an `int`, do not count. An object that only has values in such properties is omitted as well. Use `[YamlIgnore(Condition = YamlIgnoreCondition.Never)]` on a property to always write it.

### IgnoreEmptyCollections and IgnoreEmptyStrings

Omit properties that hold an empty collection or an empty string. `[KeepEmptyValue]` excludes a property from this.

### Scalar Styles

`DefaultScalarStyle` sets the style of all string values. `ScalarStyleSelector` chooses it for each value:

```csharp
var options = new YamlSerializerOptions(MySerializerContext.Default.Options)
{
    // Keep Helm expressions as they are and quote everything else
    ScalarStyleSelector = value => value.StartsWith("{{")
        ? ScalarStyle.Verbatim
        : ScalarStyle.DoubleQuoted
};
```

Quotes are used instead if a value cannot be written in the requested style. Only `Verbatim` writes the text without any checks, so the result may not be valid YAML. Keys and values of other types are not affected by these options.

### Formatting

| Option | Effect |
|--------|--------|
| `IndentSize` | Number of spaces per level, 2 by default |
| `IndentSequenceItems` | Indents the items of a sequence below their key, on by default |
| `AlwaysWriteDecimalPoint` | Writes `1.0` instead of `1` for `double` and `float` |
| `NewLine` | `"\n"` (default) or `"\r\n"` |

### Property Naming Policies

| Policy | Example |
|--------|---------|
| `KebabCase` (default) | `firstName` → `first-name` |
| `CamelCase` | `FirstName` → `firstName` |
| `SnakeCase` | `FirstName` → `first_name` |
| `null` (`YamlSerializerOptions` only) | `FirstName` → `FirstName` |

---

## Property Attributes

### YamlPropertyName

Override the YAML property name:

```csharp
public class Product
{
    [YamlPropertyName("product-id")]
    public string Id { get; set; } = "";
}
```

### YamlIgnore

Exclude a property from serialization:

```csharp
public class User
{
    public string Name { get; set; } = "";
    
    [YamlIgnore]
    public string PasswordHash { get; set; } = "";
}
```

### YamlPropertyOrder

Control the order of properties in the output:

```csharp
public class Config
{
    [YamlPropertyOrder(0)]
    public string Name { get; set; } = "";
    
    [YamlPropertyOrder(1)]
    public string Version { get; set; } = "";
    
    [YamlPropertyOrder(2)]
    public Dictionary<string, string>? Settings { get; set; }
}
```

### KeepNullValue

Write a property even if it is `null` and `IgnoreNullValues` is set:

```csharp
[KeepNullValue]
public string? Fallback { get; set; }
```

### KeepEmptyValue

Write a property even if it is an empty string or collection and `IgnoreEmptyStrings` or `IgnoreEmptyCollections` is set:

```csharp
[KeepEmptyValue]
public string Namespace { get; set; } = "";
```

### YamlScalarStyle and YamlCollectionStyle

Set the style of a single property:

```csharp
public class Job
{
    [YamlScalarStyle(ScalarStyle.Literal)]
    public string Script { get; set; } = "";

    [YamlCollectionStyle(CollectionStyle.Flow)]
    public List<string> Command { get; set; } = [];
}
```

```yaml
script: |
  make
  make test
command: [sh, '-c']
```

---

## Free-Form Content

Members of type `object` or `dynamic` are a compile error, since their content is only known at runtime. `YamlValue` represents such content with types. It is an immutable null, boolean, integer, float, string, sequence or mapping:

```csharp
public class Chart
{
    public Dictionary<string, YamlValue> Values { get; set; } = [];
}

chart.Values["replicas"] = 3;
chart.Values["image"] = YamlValue.Mapping(
    new("name", "web"),
    new("tag", "1.0"));

if (chart.Values["image"].TryGetValue("tag", out var tag))
{
    Console.WriteLine(tag.GetString());
}
```

The string `"1.0"` is written with quotes and remains a string when it is read again.

---

## Reading Rules

A value that does not fit its type throws a `YamlException` with its position. Examples are `port: abc` for an `int` or `users: 3` for a list. The message does not contain the value, since it could be a secret.

These cases are not errors:

- A null value, also for types such as `int`, which get their default value
- A property that the type does not have

An alias (`*name`) is read like the node it refers to, so each alias creates an object of its own. These aliases throw a `YamlException`:

- An alias without an earlier anchor of that name in the document
- An alias inside the node that it refers to
- Aliases that repeat more than 10 MB in total

### Merge Keys

Merge keys (`<<`) are not part of YAML 1.2. By default, a plain `<<` key throws a `YamlException` in objects and in dictionaries with string keys, and `YamlValue` keeps it as an ordinary property. A quoted `"<<"` is a normal key everywhere.

Set `AllowMergeKeys` to resolve them in all types of a context:

```csharp
[YamlSerializable(typeof(ComposeFile))]
[YamlSourceGenerationOptions(AllowMergeKeys = true)]
public partial class ComposeContext : YamlSerializerContext { }
```

```yaml
x-defaults: &defaults
  restart: always
  image: base

services:
  web:
    <<: *defaults
    image: nginx   # restart is "always", image is "nginx"
```

- The value is a mapping, an alias of one, or a sequence of these. Anything else throws a `YamlException`
- Entries of the mapping itself take precedence, wherever the `<<` is, and also if their value is null
- In a sequence, earlier mappings take precedence over later ones
- Only the entries of the mapping are merged, not the content of their values
- Merged mappings can have merge keys themselves
- Merge keys are never written. The merged entries are written instead

### Streams With Several Documents

`Deserialize` and `DeserializeAsync` return the first document of a stream. `DeserializeAsyncEnumerable` returns all of them, one after the other:

```csharp
await using var stream = File.OpenRead("manifests.yaml");

await foreach (var manifest in YamlSerializer.DeserializeAsyncEnumerable(stream, MyContext.Default.Manifest))
{
    Console.WriteLine(manifest?.Kind);
}
```

- Only the current document is held in memory, together with what was already read of the next ones
- A document is returned when its end was read: a `...` marker, the `---` of the next document, or the end of the stream. If a sender keeps the stream open, it should end each document with `...`, otherwise the document is only returned when the next one starts
- All documents have the same type. Use `YamlValue` if they differ
- A document without content is returned as null. Parts with only comments are skipped
- An invalid document throws a `YamlException` with its position in the stream, after the documents before it were returned
- The stream is not disposed

The setting is applied when the code is generated. Without it, the generated code has no logic for merging.

If the type of a property depends on a [sibling discriminator](#sibling-discrimination), the property cannot be in the mapping itself while its discriminator is in a merged one. This throws a `YamlException`.

Custom converters that read a mapping can use `YamlMergeKeys` to do the same.

---

## Custom Converters

A converter controls how a value is read and written. Apply it to a property or to a type:

```csharp
public class SemVerConverter : YamlConverter<SemVer>
{
    public override SemVer? Read(ref Utf8YamlReader reader, YamlSerializerOptions options)
    {
        var text = reader.GetString();
        reader.Read();
        return text is null ? null : SemVer.Parse(text);
    }

    public override void Write(Utf8YamlWriter writer, SemVer value, YamlSerializerOptions options) =>
        writer.WriteString(value.ToString());
}

public class Package
{
    [YamlConverter(typeof(SemVerConverter))]
    public SemVer? Version { get; set; }
}
```

`Read` starts at the first token of the value and has to move past the last one. One converter instance is shared by all values, so converters should not have state.

To report a value that does not fit, throw `YamlReadErrors.UnexpectedValue(in reader, "a version")`. The exception contains the position.

---

## Diagnostics

| ID | Severity | Meaning |
|----|----------|---------|
| YAML001 | Error | `[YamlPropertyOrder]` is used in a context with alphabetical order |
| YAML002 | Error | A member is of type `object` or `dynamic`. Use a specific type or `YamlValue` |
| YAML003 | Warning | A type is used but not registered. It is ignored when reading and written with `ToString()` |
| YAML004 | Error | Two properties of a type have the same name in YAML |
| YAML005 | Error | `[YamlSiblingDiscriminator]` refers to a property that does not exist |

---

## Best Practices

### 1. Register All Types

Ensure all types in your object graph are registered:

```csharp
[YamlSerializable(typeof(Parent))]
[YamlSerializable(typeof(Child))]       // Don't forget nested types
[YamlSerializable(typeof(GrandChild))]  // Or deeply nested ones
public partial class MyContext : YamlSerializerContext { }
```

### 2. Use Property Order for Readability

Order important properties first:

```csharp
public class Service
{
    [YamlPropertyOrder(0)]
    public string Name { get; set; } = "";  // Name first
    
    [YamlPropertyOrder(1)]
    public string Type { get; set; } = "";  // Then type
    
    // Other properties follow
    public List<string>? Tags { get; set; }
}
```

### 3. Prefer Explicit Contexts for Libraries

If you're building a library, accept `YamlTypeInfo<T>` or context parameters rather than relying on default resolvers:

```csharp
public class MyLibrary
{
    public T LoadConfig<T>(string path, YamlTypeInfo<T> typeInfo)
    {
        var yaml = File.ReadAllText(path);
        return YamlSerializer.Deserialize(yaml, typeInfo)!;
    }
}
```

### 4. Test Round-Trips

Always test that your types can round-trip correctly:

```csharp
[Fact]
public void Config_RoundTrips_Correctly()
{
    var original = new Config { Name = "test", Value = 42 };
    
    var yaml = YamlSerializer.Serialize(original, MyContext.Default.Config);
    var result = YamlSerializer.Deserialize(yaml, MyContext.Default.Config);
    
    Assert.Equal(original.Name, result?.Name);
    Assert.Equal(original.Value, result?.Value);
}
```
