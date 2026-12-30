# Yamlify

Type-safe, source-generated YAML 1.2 for .NET, without reflection.

[![NuGet](https://img.shields.io/nuget/v/Yamlify.svg)](https://www.nuget.org/packages/Yamlify)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

## Features

- **Source-generated** - Serialization code is generated at compile time, so there is no reflection at runtime and it works with Native AOT and trimming
- **Type-safe** - Members of type `object` are a compile error. Free-form content is represented by the typed `YamlValue`
- **Low-allocation parsing** - `Utf8YamlReader` is a `ref struct` that works directly on UTF-8 bytes
- **Control over the output** - Quoting, block and flow style, and which empty values are omitted
- **Familiar API** - Similar patterns to `System.Text.Json`

## How It Is Tested

Every pull request runs these tests:

- **YAML 1.2 conformance** - The reader is compared event by event with the official [yaml-test-suite](https://github.com/yaml/yaml-test-suite) (v2022-01-17). 404 of its 406 cases run and pass, including those that must be rejected. The other two are variants of `ZYU8`, which the suite itself marks as skipped
- **Real-world models** - The Kubernetes and Docker Compose models of [Aspire](https://github.com/microsoft/aspire) are read from 188 of its published snapshots and written back, and the output must be identical to the snapshot
- **Generated code** - Round trips for the supported types, and the errors and warnings of the source generator

## Known Limitations

- Merge keys (`<<`) are not part of YAML 1.2 and throw a `YamlException` by default. Set [`AllowMergeKeys`](docs/serialization.md#merge-keys) to resolve them
- A single document has to fit in memory. Streams with several documents can be read [one document at a time](docs/serialization.md#streams-with-several-documents)

## Installation

```bash
dotnet add package Yamlify
```

## Quick Start

### 1. Define your types and context

```csharp
using Yamlify.Serialization;

// Your data types
public class Person
{
    public string Name { get; set; } = "";
    public int Age { get; set; }
    public List<string>? Tags { get; set; }
}

// Register types for source generation
[YamlSerializable(typeof(Person))]
public partial class MySerializerContext : YamlSerializerContext { }
```

### 2. Serialize to YAML

```csharp
var person = new Person
{
    Name = "John Doe",
    Age = 30,
    Tags = ["developer", "yaml"]
};

// Option A: Pass context explicitly
string yaml = YamlSerializer.Serialize(person, MySerializerContext.Default.Person);

// Option B: Set default resolver once, use simple API everywhere
YamlSerializerOptions.Default.TypeInfoResolver = MySerializerContext.Default;
string yaml = YamlSerializer.Serialize(person);  // No context needed!

// Output:
// name: John Doe
// age: 30
// tags:
//   - developer
//   - yaml
```

### 3. Deserialize from YAML

```csharp
var yaml = """
    name: Jane Smith
    age: 25
    tags:
      - designer
    """;

// With explicit context
var person = YamlSerializer.Deserialize<Person>(yaml, MySerializerContext.Default.Person);

// Or with default resolver configured
var person = YamlSerializer.Deserialize<Person>(yaml);
```

## Serialization Options

```csharp
var options = new YamlSerializerOptions
{
    // Property naming
    PropertyNamingPolicy = YamlNamingPolicy.CamelCase,  // or SnakeCase, KebabCase (default)
    
    // Null handling
    IgnoreNullValues = true,        // Omit properties with null values
    IgnoreEmptyObjects = true,      // Omit nested objects without any values
    
    // Circular references
    ReferenceHandler = ReferenceHandler.IgnoreCycles,
    
    // Formatting
    WriteIndented = true,
    IndentSize = 2
};

var yaml = YamlSerializer.Serialize(person, MySerializerContext.Default.Person, options);
```

> See the [Serialization Guide](docs/serialization.md#serialization-options) for more details.

## Attributes

### Property Customization

```csharp
public class Product
{
    [YamlPropertyName("product-id")]
    public string Id { get; set; } = "";
    
    [YamlIgnore]
    public string InternalCode { get; set; } = "";
    
    [YamlPropertyOrder(1)]
    public string Name { get; set; } = "";
    
    [YamlPropertyOrder(2)]
    public decimal Price { get; set; }
}
```

### Free-Form Content

Use `YamlValue` where the structure is not known at compile time:

```csharp
public class Chart
{
    public string Name { get; set; } = "";
    public Dictionary<string, YamlValue> Values { get; set; } = [];
}

chart.Values["replicas"] = 3;
chart.Values["ports"] = YamlValue.Sequence(80, 443);
```

### Polymorphic Serialization

Yamlify supports polymorphic type hierarchies with type discriminators:

```csharp
[YamlPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[YamlDerivedType(typeof(Dog), "dog")]
[YamlDerivedType(typeof(Cat), "cat")]
public abstract class Animal
{
    public string Name { get; set; } = "";
}

public class Dog : Animal { public string Breed { get; set; } = ""; }
public class Cat : Animal { public bool IsIndoor { get; set; } }
```

```yaml
$type: dog
name: Buddy
breed: Golden Retriever
```

### Sibling Discrimination

For configurations where the type is determined by a sibling property (e.g., an enum):

```csharp
public class ConfigItem
{
    public string Name { get; set; } = "";
    public ValueType Type { get; set; }
    
    [YamlSiblingDiscriminator(nameof(Type))]
    [YamlDiscriminatorMapping(nameof(ValueType.String), typeof(StringValue))]
    [YamlDiscriminatorMapping(nameof(ValueType.Integer), typeof(IntegerValue))]
    public ConfigValue? Value { get; set; }
}
```

> See the [Serialization Guide](docs/serialization.md#polymorphic-serialization) for complete polymorphism documentation.

## Low-Level Reader API

For advanced scenarios, use the low-level reader directly:

```csharp
using Yamlify;

var yaml = """
    name: John
    age: 30
    """u8;

var reader = new Utf8YamlReader(yaml);
while (reader.Read())
{
    Console.WriteLine($"{reader.TokenType}: {reader.GetString()}");
}
```

## Documentation

- [Serialization Guide](docs/serialization.md) - Polymorphism, free-form content, options, attributes, and diagnostics
- [Architecture & Internals](docs/architecture.md) - Deep dive into parser design

## Building & Testing

### Clone the repository

```bash
# Clone with submodules (recommended)
git clone --recurse-submodules https://github.com/SwissLife-OSS/yamlify.git

# Or if already cloned, initialize submodules
git submodule update --init --recursive
```

### Run tests

```bash
dotnet test
```

The official [yaml-test-suite](https://github.com/yaml/yaml-test-suite) is included as a git submodule.

## License

MIT License - see [LICENSE](LICENSE) for details.
