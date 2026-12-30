using System.Buffers;

namespace Yamlify.Serialization;

/// <summary>
/// Holds the bytes that were read from a stream and not used yet, in an array from the shared pool.
/// </summary>
internal sealed class PooledStreamBuffer : IDisposable
{
    private const int DefaultCapacity = 16 * 1024;

    private byte[]? _bytes;
    private int _start;
    private int _end;

    private PooledStreamBuffer(int capacity)
    {
        _bytes = ArrayPool<byte>.Shared.Rent(capacity);
    }

    /// <summary>
    /// Creates a buffer for a stream that is read piece by piece.
    /// </summary>
    public static PooledStreamBuffer Create() => new(DefaultCapacity);

    /// <summary>
    /// Creates a buffer that can hold the rest of the stream, if its length is known.
    /// </summary>
    public static PooledStreamBuffer CreateFor(Stream stream)
    {
        if (!stream.CanSeek)
        {
            return Create();
        }

        // The additional byte leaves room for the last read, which finds the end of the stream.
        var remaining = stream.Length - stream.Position + 1;
        return new PooledStreamBuffer((int)Math.Clamp(remaining, 1, Array.MaxLength));
    }

    public ReadOnlySpan<byte> Unread => _bytes.AsSpan(_start, _end - _start);

    /// <summary>
    /// Reads the next bytes that the stream has available.
    /// </summary>
    /// <returns><c>false</c> at the end of the stream.</returns>
    public bool Fill(Stream stream)
    {
        var read = stream.Read(GetFreeMemory().Span);
        _end += read;
        return read > 0;
    }

    /// <inheritdoc cref="Fill"/>
    public async ValueTask<bool> FillAsync(Stream stream, CancellationToken cancellationToken)
    {
        var read = await stream.ReadAsync(GetFreeMemory(), cancellationToken).ConfigureAwait(false);
        _end += read;
        return read > 0;
    }

    /// <summary>
    /// Removes bytes from the start of <see cref="Unread"/>.
    /// </summary>
    public void Advance(int count) => _start += count;

    public void Dispose()
    {
        if (_bytes is { } bytes)
        {
            _bytes = null;
            _start = _end = 0;
            Return(bytes);
        }
    }

    private Memory<byte> GetFreeMemory()
    {
        ObjectDisposedException.ThrowIf(_bytes is null, this);

        if (_start == _end)
        {
            _start = _end = 0;
        }

        if (_end == _bytes.Length)
        {
            MakeRoom();
        }

        return _bytes.AsMemory(_end);
    }

    private void MakeRoom()
    {
        var bytes = _bytes!;
        var unread = Unread;

        // Moving few bytes to free many keeps the total cost proportional to the input.
        if (unread.Length <= bytes.Length / 2)
        {
            unread.CopyTo(bytes);
        }
        else
        {
            if (bytes.Length == Array.MaxLength)
            {
                throw new IOException("The YAML document is too large to be held in memory.");
            }

            var larger = ArrayPool<byte>.Shared.Rent((int)Math.Min(bytes.Length * 2L, Array.MaxLength));
            unread.CopyTo(larger);
            _bytes = larger;
            Return(bytes);
        }

        _end -= _start;
        _start = 0;
    }

    /// <summary>
    /// Clears the array before others get it, because configuration files often contain credentials.
    /// </summary>
    private static void Return(byte[] bytes) => ArrayPool<byte>.Shared.Return(bytes, clearArray: true);
}
