using System.Buffers.Binary;
using System.Text;

namespace PS2RDCHTManager;

/// <summary>
/// Read-only, seekable view of a ZSO (ZISO) image as if it were the plain ISO.
///
/// ZSO layout (little endian):
///   0x00  char[4]  "ZISO"
///   0x04  uint32   header size (0x18)
///   0x08  uint64   uncompressed size in bytes
///   0x10  uint32   block size (normally 2048)
///   0x14  uint8    version
///   0x15  uint8    index alignment shift
///   0x16  uint16   reserved
///   0x18  uint32[] block index, (blockCount + 1) entries.
///                  Bit 31 set = block stored uncompressed, otherwise LZ4 (raw block format).
///                  Offset in file = (entry &amp; 0x7FFFFFFF) &lt;&lt; align.
/// </summary>
public sealed class ZsoStream : Stream
{
    private const uint PlainFlag = 0x80000000;

    private readonly Stream _file;
    private readonly uint[] _index;
    private readonly int _blockSize;
    private readonly int _align;
    private readonly long _length;

    private long _position;
    private long _cachedBlock = -1;
    private readonly byte[] _blockBuffer;
    private byte[] _compressedBuffer = Array.Empty<byte>();

    public ZsoStream(string path)
        : this(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.RandomAccess))
    {
    }

    public ZsoStream(Stream file)
    {
        _file = file;

        byte[] header = new byte[0x18];
        _file.Position = 0;
        _file.ReadExactly(header);

        if (!IsZsoHeader(header))
            throw new InvalidDataException("Not a ZSO file (missing 'ZISO' signature).");

        uint headerSize = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(0x04));
        _length = checked((long)BinaryPrimitives.ReadUInt64LittleEndian(header.AsSpan(0x08)));
        _blockSize = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(0x10)));
        _align = header[0x15];

        if (headerSize < 0x18 || _blockSize <= 0 || _blockSize > 1 << 20 || _align > 31 || _length <= 0)
            throw new InvalidDataException("ZSO header contains invalid values.");

        long blockCount = (_length + _blockSize - 1) / _blockSize;
        if (blockCount + 1 > int.MaxValue / 4)
            throw new InvalidDataException("ZSO block index is too large.");

        byte[] indexBytes = new byte[(blockCount + 1) * 4];
        _file.Position = headerSize;
        _file.ReadExactly(indexBytes);

        _index = new uint[blockCount + 1];
        for (int i = 0; i < _index.Length; i++)
            _index[i] = BinaryPrimitives.ReadUInt32LittleEndian(indexBytes.AsSpan(i * 4));

        _blockBuffer = new byte[_blockSize];
    }

    public static bool IsZsoFile(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        Span<byte> magic = stackalloc byte[4];
        return fs.Read(magic) == 4 && IsZsoHeader(magic);
    }

    private static bool IsZsoHeader(ReadOnlySpan<byte> header) =>
        header.Length >= 4 && Encoding.ASCII.GetString(header[..4]) == "ZISO";

    public override bool CanRead => true;
    public override bool CanSeek => true;
    public override bool CanWrite => false;
    public override long Length => _length;

    public override long Position
    {
        get => _position;
        set
        {
            if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            _position = value;
        }
    }

    public override int Read(byte[] buffer, int offset, int count) =>
        Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        int total = 0;

        while (buffer.Length > 0 && _position < _length)
        {
            long block = _position / _blockSize;
            int inBlock = (int)(_position % _blockSize);

            LoadBlock(block);

            int validInBlock = (int)Math.Min(_blockSize, _length - block * _blockSize);
            int n = Math.Min(buffer.Length, validInBlock - inBlock);

            _blockBuffer.AsSpan(inBlock, n).CopyTo(buffer);
            buffer = buffer[n..];
            _position += n;
            total += n;
        }

        return total;
    }

    private void LoadBlock(long block)
    {
        if (block == _cachedBlock)
            return;

        uint entry = _index[block];
        uint next = _index[block + 1];

        long start = (long)(entry & ~PlainFlag) << _align;
        long end = (long)(next & ~PlainFlag) << _align;
        long size = end - start;

        if (size <= 0 || size > _blockSize * 2L || start + size > _file.Length)
            throw new InvalidDataException($"ZSO block {block} has an invalid index entry.");

        _file.Position = start;

        if ((entry & PlainFlag) != 0)
        {
            int toRead = (int)Math.Min(size, _blockSize);
            _file.ReadExactly(_blockBuffer, 0, toRead);
            if (toRead < _blockSize)
                Array.Clear(_blockBuffer, toRead, _blockSize - toRead);
        }
        else
        {
            if (_compressedBuffer.Length < size)
                _compressedBuffer = new byte[size];

            _file.ReadExactly(_compressedBuffer, 0, (int)size);

            int written = Lz4.DecompressBlock(_compressedBuffer.AsSpan(0, (int)size), _blockBuffer);
            if (written < _blockSize)
                Array.Clear(_blockBuffer, written, _blockSize - written);
        }

        _cachedBlock = block;
    }

    public override long Seek(long offset, SeekOrigin origin)
    {
        Position = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => _position + offset,
            SeekOrigin.End => _length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin))
        };
        return _position;
    }

    public override void Flush() { }
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _file.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Minimal LZ4 raw-block decoder (no frame header), as used by ZSO.</summary>
internal static class Lz4
{
    public static int DecompressBlock(ReadOnlySpan<byte> src, Span<byte> dst)
    {
        int s = 0, d = 0;

        while (s < src.Length)
        {
            int token = src[s++];

            // Literals
            int literalLength = token >> 4;
            if (literalLength == 15)
            {
                byte b;
                do
                {
                    if (s >= src.Length) throw Corrupt();
                    b = src[s++];
                    literalLength += b;
                } while (b == 255);
            }

            if (s + literalLength > src.Length) throw Corrupt();

            int literalCopy = Math.Min(literalLength, dst.Length - d);
            src.Slice(s, literalCopy).CopyTo(dst[d..]);
            s += literalLength;
            d += literalCopy;

            // The last sequence ends after its literals; output may also be full.
            if (s >= src.Length || d >= dst.Length)
                break;

            // Match
            if (s + 2 > src.Length) throw Corrupt();
            int matchOffset = src[s] | (src[s + 1] << 8);
            s += 2;
            if (matchOffset == 0 || matchOffset > d) throw Corrupt();

            int matchLength = token & 0x0F;
            if (matchLength == 15)
            {
                byte b;
                do
                {
                    if (s >= src.Length) throw Corrupt();
                    b = src[s++];
                    matchLength += b;
                } while (b == 255);
            }
            matchLength += 4;

            int matchStart = d - matchOffset;
            int end = Math.Min(d + matchLength, dst.Length);

            // Byte-by-byte copy: matches may overlap their own output.
            while (d < end)
                dst[d++] = dst[matchStart++];
        }

        return d;
    }

    private static InvalidDataException Corrupt() =>
        new("Corrupt LZ4 data in ZSO block.");
}
