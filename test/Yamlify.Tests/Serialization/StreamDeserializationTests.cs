using System.Text;
using Yamlify.Serialization;
using Yamlify.Tests.TestSuite;

namespace Yamlify.Tests.Serialization;

[YamlSerializable<YamlValue>]
[YamlSerializable<SimpleClass>]
public partial class StreamContext : YamlSerializerContext;

public class StreamDeserializationTests
{
    [Theory]
    [MemberData(nameof(YamlTestSuiteTests.GetAllTestCases), MemberType = typeof(YamlTestSuiteTests))]
    public async Task DeserializeAsyncEnumerable_AnyReadSize_GivesTheDocumentsOfTheReader(string testId, string testName)
    {
        _ = testName;
        var yaml = Encoding.UTF8.GetBytes(YamlTestSuiteLoader.GetTestCaseById(testId)!.Yaml);
        var (expected, expectedFailure) = ReadWithReader(yaml);

        foreach (var readSize in new[] { 1, 5, int.MaxValue })
        {
            var (actual, failure) = await ReadAllAsync(new ChunkedStream(yaml, readSize));

            Assert.Equal(expected, actual);
            Assert.Equal(expectedFailure is null, failure is null);
        }
    }

    [Theory]
    [InlineData("", new string[0])]
    [InlineData("# comment\n...\n...\n", new string[0])]
    [InlineData("a", new[] { "a" })]
    [InlineData("a\n---\nb\n", new[] { "a", "b" })]
    [InlineData("a\r---\rb\r", new[] { "a", "b" })]
    [InlineData("a\r\n...\r\n---\r\nb\r\n", new[] { "a", "b" })]
    [InlineData("---\n---\nb\n---", new[] { null, "b", null })]
    [InlineData("# x\n--- a\n# y\n--- # z\nb\n... # z\n# end", new[] { "a", "b" })]
    [InlineData("|\n ---\n ...\n--- ---a\n", new[] { "---\n...\n", "---a" })]
    [InlineData("%YAML 1.2\n--- a\n...\n%YAML 1.2\n---\nb\n", new[] { "a", "b" })]
    [InlineData("\uFEFFa\n...\n\uFEFF--- b\n...\n\uFEFF# x\nc\n", new[] { "a", "b", "c" })]
    public async Task DeserializeAsyncEnumerable_SplitsAtDocumentMarkers(string yaml, string?[] expected)
    {
        var bytes = Encoding.UTF8.GetBytes(yaml);
        var (expectedValues, _) = ReadWithReader(bytes);

        var (actual, failure) = await ReadAllAsync(new ChunkedStream(bytes, 1));

        Assert.Null(failure);
        Assert.Equal(expected, actual.Select(value => value.Kind == YamlValueKind.Null ? null : value.GetString()));
        Assert.Equal(expectedValues, actual);
    }

    [Theory]
    [InlineData("name: a\n...\n")]
    [InlineData("name: a\n---\n")]
    public async Task DeserializeAsyncEnumerable_EndOfDocumentReceived_ReturnsItWithoutReadingOn(string yaml)
    {
        var stream = new ChunkedStream(Encoding.UTF8.GetBytes(yaml), int.MaxValue) { ThrowsAtEnd = true };

        await using var documents = YamlSerializer
            .DeserializeAsyncEnumerable(stream, StreamContext.Default.SimpleClass)
            .GetAsyncEnumerator();

        Assert.True(await documents.MoveNextAsync());
        Assert.Equal("a", documents.Current!.Name);
        await Assert.ThrowsAsync<IOException>(async () => await documents.MoveNextAsync());
    }

    [Fact]
    public async Task DeserializeAsyncEnumerable_InvalidDocument_ThrowsWithThePositionInTheStream()
    {
        const string yaml = "name: a\n--- # b\r\nname: b\r\n...\n# c\nname: c\nvalue: x\n";
        var names = new List<string>();

        var exception = await Assert.ThrowsAsync<YamlException>(async () =>
        {
            var stream = new ChunkedStream(Encoding.UTF8.GetBytes(yaml), 1);
            await foreach (var item in YamlSerializer.DeserializeAsyncEnumerable(stream, StreamContext.Default.SimpleClass))
            {
                names.Add(item!.Name);
            }
        });

        Assert.Equal(["a", "b"], names);
        var position = Assert.NotNull(exception.Position);
        Assert.Equal((yaml.IndexOf('x'), 7, 8), (position.Offset, position.Line, position.Column));
    }

    [Fact]
    public async Task DeserializeAsyncEnumerable_InvalidContentAfterTheValue_Throws()
    {
        var (values, failure) = await ReadAllAsync(new ChunkedStream("a\n---\n[b]\nc\n"u8.ToArray(), int.MaxValue));

        Assert.Equal(["a"], values);
        Assert.IsType<YamlException>(failure);
    }

    [Fact]
    public async Task DeserializeAsyncEnumerable_DocumentsLargerThanTheBuffer_AreComplete()
    {
        int[] lengths = [10, 200_000, 3, 16_384, 50_000, 0, 70_000];
        var yaml = string.Join("---\n", lengths.Select((length, i) => $"name: '{new string((char)('a' + i), length)}'\n"));
        var stream = new ChunkedStream(Encoding.UTF8.GetBytes(yaml), 1_000);

        var names = new List<string>();
        await foreach (var item in YamlSerializer.DeserializeAsyncEnumerable(stream, StreamContext.Default.SimpleClass))
        {
            names.Add(item!.Name);
        }

        Assert.Equal(lengths.Select((length, i) => new string((char)('a' + i), length)), names);
    }

    [Fact]
    public async Task DeserializeAsyncEnumerable_Cancelled_StopsBetweenBufferedDocuments()
    {
        using var cancellation = new CancellationTokenSource();
        var stream = new MemoryStream("a\n---\nb\n"u8.ToArray());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var value in YamlSerializer
                .DeserializeAsyncEnumerable(stream, StreamContext.Default.YamlValue)
                .WithCancellation(cancellation.Token))
            {
                Assert.Equal("a", value);
                cancellation.Cancel();
            }
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deserialize_StreamWithManyReads_ReadsItCompletelyFromItsPosition(bool canSeek)
    {
        var name = new string('n', 100_000);
        var yaml = Encoding.UTF8.GetBytes($"skipped\nname: {name}\nvalue: 42\n");

        var result = YamlSerializer.Deserialize(CreateStream(), StreamContext.Default.SimpleClass)!;
        var asyncResult = (await YamlSerializer.DeserializeAsync(CreateStream(), StreamContext.Default.SimpleClass))!;

        Assert.Equal((name, 42), (result.Name, result.Value));
        Assert.Equal((name, 42), (asyncResult.Name, asyncResult.Value));

        ChunkedStream CreateStream() => new(yaml, 999) { IsSeekable = canSeek, Position = "skipped\n".Length };
    }

    [Fact]
    public void Deserialize_AliasesInSeveralDocuments_AreLimitedPerDocument()
    {
        var document = $"---\n- &a {new string('x', 1_000_000)}\n{string.Concat(Enumerable.Repeat("- *a\n", 6))}";
        var reader = new Utf8YamlReader(Encoding.UTF8.GetBytes(document + document));

        var count = 0;
        while (reader.Read())
        {
            if (reader.TokenType == YamlTokenType.DocumentStart)
            {
                reader.Read();
                Assert.NotNull(YamlSerializer.Deserialize(ref reader, StreamContext.Default.YamlValue));
                count++;
            }
        }

        Assert.Equal(2, count);
    }

    private static (List<YamlValue> Values, Exception? Failure) ReadWithReader(byte[] yaml)
    {
        var values = new List<YamlValue>();
        try
        {
            var reader = new Utf8YamlReader(yaml);
            while (reader.Read())
            {
                if (reader.TokenType == YamlTokenType.DocumentStart)
                {
                    reader.Read();
                    var value = YamlSerializer.Deserialize(ref reader, StreamContext.Default.YamlValue);
                    Assert.Equal(YamlTokenType.DocumentEnd, reader.TokenType);
                    values.Add(value ?? YamlValue.Null);
                }
            }

            return (values, null);
        }
        catch (YamlException exception)
        {
            return (values, exception);
        }
    }

    private static async Task<(List<YamlValue> Values, Exception? Failure)> ReadAllAsync(Stream stream)
    {
        var values = new List<YamlValue>();
        try
        {
            await foreach (var value in YamlSerializer.DeserializeAsyncEnumerable(stream, StreamContext.Default.YamlValue))
            {
                values.Add(value ?? YamlValue.Null);
            }

            return (values, null);
        }
        catch (YamlException exception)
        {
            return (values, exception);
        }
    }

    /// <summary>
    /// Returns a limited number of bytes per read, like a network stream.
    /// </summary>
    private sealed class ChunkedStream(byte[] content, int readSize) : MemoryStream(content)
    {
        public bool IsSeekable { get; init; }

        public bool ThrowsAtEnd { get; init; }

        public override bool CanSeek => IsSeekable;

        public override int Read(Span<byte> buffer)
        {
            var read = base.Read(buffer[..Math.Min(buffer.Length, readSize)]);
            return read == 0 && ThrowsAtEnd ? throw new IOException("Read past the available bytes.") : read;
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => ValueTask.FromResult(Read(buffer.Span));
    }
}
