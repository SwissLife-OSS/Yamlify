# Yamlify Architecture

High-level overview of the parser design and architectural decisions.

> For usage documentation, see the main [README](../README.md).  
> For serialization features, see the [Serialization Guide](./serialization.md).

## Design Principles

1. **Work on the source buffer** - Tokens refer to ranges of the UTF-8 input. Text is only decoded when it is asked for
2. **Pull-based API** - Like `System.Text.Json.Utf8JsonReader`, the caller controls iteration
3. **Follow the specification** - The code is structured by the productions of YAML 1.2 and tested against the official yaml-test-suite

## Reader

`Utf8YamlReader` is a `ref struct` that keeps the position in the input and the collections that are currently open. Each call of `Read()` produces one token.

### Open Collections

Each open collection is a frame with its kind, its indentation and what is expected next. The first frames are stored inline in the struct, and only deeply nested documents allocate more on the heap. `YamlReaderOptions.MaxDepth` limits the nesting.

### Implicit Keys

A mapping key without `?` is only recognizable by the `:` that follows it. Before a node is reported, the reader looks ahead on the same line for that indicator. If it is there, the reader reports the start of the mapping first and then the key. YAML limits implicit keys to a single line, so the lookahead is bounded and no tokens have to be buffered or inserted later.

### Anchors and Tags

Anchors, tags and aliases are reported as tokens. `YamlSerializer` leaves them out, so converters only see the content.

For that, the reader remembers its state at each anchor. At an alias it goes back to that state, reads the node again and then continues after the alias. This needs no buffer for the tokens. Aliases may repeat up to 10 MB of content per document, so that a small document cannot exhaust the memory.

### Merge Keys

If a context allows merge keys (`<<`), they are resolved in a similar way. The reader steps over the value of the key and remembers where it was. At the end of the mapping it goes back and reports the merged entries as if they were part of the mapping. The generated code reads them with the same typed code, and skips those that it already has.

### Scalars

`ValueSpan` is the raw text of a scalar in the input. `GetString()` and the other getters apply folding, escape sequences and block indentation, using a pooled buffer where one is needed.

### Streams

The reader works on a contiguous span, which keeps it fast and lets it go back for aliases and merge keys. `YamlSerializer` therefore reads a stream into a pooled buffer until it has a whole document.

`DeserializeAsyncEnumerable` finds the end of a document without parsing it. YAML does not allow `---` and `...` at the start of a line as content, not even inside quotes or block scalars, so only the start of each line has to be checked. Each document is then read with the same generated code as any other input. The position is carried over, so errors refer to the whole stream.

## Writer

`Utf8YamlWriter` checks whether each string can be written in the requested style and would be read as the same string again. If not, it uses quotes. `ScalarStyle.Verbatim` turns off this check, for output that is processed further, such as templates.

## Low-Level Reader API

### Basic Usage

```csharp
var reader = new Utf8YamlReader(yamlBytes);

while (reader.Read())
{
    switch (reader.TokenType)
    {
        case YamlTokenType.MappingStart:
            // Begin processing a mapping
            break;
        case YamlTokenType.Scalar:
            string? value = reader.GetString();
            break;
    }
}
```

### Skipping Content

```csharp
// Skip entire collections without processing
if (reader.TokenType == YamlTokenType.MappingStart)
{
    reader.Skip(); // Skips to matching MappingEnd
}
```

## Source Generator

The generator creates a converter class for each registered type, nested in the serializer context. It works in these steps:

| Step | Class |
|------|-------|
| Read the attributes and members of the types | `ContextParser`, `MemberParser` |
| Report unsupported types and conflicts | `ContextValidator` |
| Generate the context with its type information | `ContextEmitter` |
| Generate the converters | `ConverterEmitter` |

See the [Serialization Guide](./serialization.md) for how to use it.
