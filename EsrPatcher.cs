using System.IO.Compression;
using System.Security.Cryptography;

namespace PS2RDCHTManager;

public enum EsrIsoStatus
{
    InvalidOrNoUdf,
    NotPatched,
    Patched
}

public static class EsrPatcher
{
    private const int SectorSize = 2048;
    private const int PayloadSectors = 12;
    private const int PayloadLength = SectorSize * PayloadSectors;

    // dvd_video_data.bin supplied with the original ESR patcher.
    // Original size: 24,576 bytes (12 x 2048-byte sectors).
    // SHA-256: d61083e8bc90a959c21958e46216a8531c2095c2f6f780b779d9489f3fd5a845
    private const string PayloadSha256 =
        "D61083E8BC90A959C21958E46216A8531C2095C2F6F780B779D9489F3FD5A845";

    private const string PayloadZlibBase64 =
        "eNrtnLFvElEcx3/v4OCORtsmJlDicIODIWg61MR0Qw6QoWJCYa1Ir7GJQqUdXDQdHBzdnByrLg7GP8DGycToxu4f0BiMjkZ97+6d7eFxodhCrv1+GH6Pd79Hfg9e+r3vLwViCt0iou6zHuOBHsx049r56bTGxxH+EJP2BZdKdTln5Nv3NjrW5qa1atRa6832qkVDopl1s142CxWaCPox16//d4X8jVcOPs/YBdfMol303fVGa0tMKyxCAAAAwOhyo9BPe9RjDG8HAAAAcCpQuf9f4XH7VZa5vjPqeP6o82xe+S3ZOSd6Ag5PZHTvGQ72DQaNfe8vMrnrhZxp3LA67aA6HzvWmGK8yq88vlzQbJ+cktfERfH6C7J+ygjLXOxYViFX3Wg0XYOvyCIa6v6aq/K1nTXc4Bv50lLVKLfW2p41ZXV/73DfAAAAwgzjevqBx9LtlK1pjBL/9qBl3mseu28MmafoIi/q7SbYrfGV5aqd/4nPNPPefNWbn6uZZTsfAAAAAOP1/8953HmXZdEh/L/r4Z/6+v/Z5JWA8Sj+P+nj/3vS/0cn5P/F3mM4OgAAAEKu/2keXyxmmXoI/b84Jv1P++j/N6n/6oT0X+xdx9EBAAAQYkSf/iM5/f8YBff/RT9/7+0FmUdnRF7ck/W3/3+5XKzYax7y2S9t7xptwJprtZv4QAAAAIAx+f81Hu+8z7K41/+rQf6/F/f1/3NnA8aj+P+Uj///Lv1/fEL+X+w9gaMDAAAg5PovtLn6KMu0I9D/ZMB4FP2f89H/H1L/tQnq/xSODgAAgBAjevSfyen/6zS4/w8AAACAk4P7c3aX6kslrv5bfZcTNEO/7NsC/18HOoJ/g1cj/d8iPCRTsrWg9NWk0xBt+vyx3FThXIFQscu2T/Du9mR0/kIk7xNNU5NoPsZndvHhA+g/9B/6D6D/0H8ATg9/AOJN/kc=";

    public static EsrIsoStatus CheckStatus(string isoPath)
    {
        if (string.IsNullOrWhiteSpace(isoPath) || !File.Exists(isoPath))
            return EsrIsoStatus.InvalidOrNoUdf;

        using FileStream iso = new(
            isoPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite);

        if (!HasUdfDescriptor(iso))
            return EsrIsoStatus.InvalidOrNoUdf;

        byte[] sector14 = ReadSector(iso, 14);

        bool patched =
            sector14[25] == (byte)'+' &&
            sector14[26] == (byte)'N' &&
            sector14[27] == (byte)'S' &&
            sector14[28] == (byte)'R';

        return patched ? EsrIsoStatus.Patched : EsrIsoStatus.NotPatched;
    }

    public static void Patch(string isoPath)
    {
        using FileStream iso = OpenIsoForWrite(isoPath);

        if (!HasUdfDescriptor(iso))
            throw new InvalidOperationException(
                "The selected ISO does not contain a valid UDF descriptor and cannot be ESR patched.");

        byte[] sector14 = ReadSector(iso, 14);

        if (IsPatchedMarker(sector14))
            throw new InvalidOperationException("This ISO is already ESR patched.");

        // Backup the original UDF sectors.
        WriteSector(iso, 14, ReadSector(iso, 34));
        WriteSector(iso, 15, ReadSector(iso, 50));

        // Redirect both descriptors to the DVD-Video structure and update UDF checksums.
        PatchDescriptorSector(iso, 34);
        PatchDescriptorSector(iso, 50);

        // Insert the fixed ESR DVD-Video/UDF structure at LBA 128-139.
        byte[] payload = GetPayload();

        iso.Position = 128L * SectorSize;
        iso.Write(payload, 0, payload.Length);

        iso.Flush(flushToDisk: true);
    }

    public static void Unpatch(string isoPath)
    {
        using FileStream iso = OpenIsoForWrite(isoPath);

        if (!HasUdfDescriptor(iso))
            throw new InvalidOperationException(
                "The selected ISO does not contain a valid UDF descriptor.");

        byte[] sector14 = ReadSector(iso, 14);

        if (!IsPatchedMarker(sector14))
            throw new InvalidOperationException("This ISO is not ESR patched.");

        // Restore original descriptor sectors from the backups made during patching.
        WriteSector(iso, 34, sector14);
        WriteSector(iso, 50, ReadSector(iso, 15));

        // Clear ESR backup sectors and the 12-sector DVD-Video structure.
        byte[] zeroSector = new byte[SectorSize];
        WriteSector(iso, 14, zeroSector);
        WriteSector(iso, 15, zeroSector);

        iso.Position = 128L * SectorSize;

        for (int i = 0; i < PayloadSectors; i++)
            iso.Write(zeroSector, 0, zeroSector.Length);

        iso.Flush(flushToDisk: true);
    }

    public static string CreateBackup(string isoPath)
    {
        if (!File.Exists(isoPath))
            throw new FileNotFoundException("ISO file not found.", isoPath);

        string directory = Path.GetDirectoryName(isoPath) ?? AppContext.BaseDirectory;
        string name = Path.GetFileNameWithoutExtension(isoPath);
        string extension = Path.GetExtension(isoPath);

        string backup = Path.Combine(directory, $"{name}.before-ESR{extension}");

        if (File.Exists(backup))
        {
            backup = Path.Combine(
                directory,
                $"{name}.before-ESR-{DateTime.Now:yyyyMMdd-HHmmss}{extension}");
        }

        File.Copy(isoPath, backup, overwrite: false);
        return backup;
    }

    private static FileStream OpenIsoForWrite(string isoPath)
    {
        if (string.IsNullOrWhiteSpace(isoPath) || !File.Exists(isoPath))
            throw new FileNotFoundException("ISO file not found.", isoPath);

        FileStream iso = new(
            isoPath,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None);

        long minimumLength = (128L + PayloadSectors) * SectorSize;

        if (iso.Length < minimumLength)
        {
            iso.Dispose();
            throw new InvalidOperationException("The selected file is too small to be a PS2 DVD ISO.");
        }

        return iso;
    }

    private static bool HasUdfDescriptor(FileStream iso)
    {
        byte[] sector = new byte[SectorSize];

        // Matches the original ESR patcher:
        // seek to (2048 * i) + 32768 and check bytes +1..+3 for "NSR".
        for (int i = 1; i < 64; i++)
        {
            long offset = (SectorSize * (long)i) + 32768L;

            if (offset + SectorSize > iso.Length)
                break;

            iso.Position = offset;

            int read = ReadExactly(iso, sector);

            if (read != SectorSize)
                break;

            if (sector[1] == (byte)'N' &&
                sector[2] == (byte)'S' &&
                sector[3] == (byte)'R')
                return true;
        }

        return false;
    }

    private static bool IsPatchedMarker(byte[] sector14)
    {
        return
            sector14.Length >= 29 &&
            sector14[25] == (byte)'+' &&
            sector14[26] == (byte)'N' &&
            sector14[27] == (byte)'S' &&
            sector14[28] == (byte)'R';
    }

    private static byte[] ReadSector(FileStream iso, int lba)
    {
        byte[] buffer = new byte[SectorSize];
        iso.Position = (long)lba * SectorSize;

        if (ReadExactly(iso, buffer) != SectorSize)
            throw new EndOfStreamException($"Could not read LBA {lba}.");

        return buffer;
    }

    private static void WriteSector(FileStream iso, int lba, byte[] buffer)
    {
        if (buffer.Length != SectorSize)
            throw new ArgumentException("Sector buffer must be exactly 2048 bytes.", nameof(buffer));

        iso.Position = (long)lba * SectorSize;
        iso.Write(buffer, 0, buffer.Length);
    }

    private static int ReadExactly(Stream stream, byte[] buffer)
    {
        int total = 0;

        while (total < buffer.Length)
        {
            int read = stream.Read(buffer, total, buffer.Length - total);

            if (read <= 0)
                break;

            total += read;
        }

        return total;
    }

    private static void PatchDescriptorSector(FileStream iso, int lba)
    {
        byte[] buffer = ReadSector(iso, lba);

        // ESR redirects the UDF File Set Descriptor extent to LBA 128.
        buffer[0xBC] = 0x80;
        buffer[0xBD] = 0x00;

        ushort descriptorCrcLength = ReadUInt16LE(buffer, 10);

        if (16 + descriptorCrcLength > buffer.Length)
        {
            throw new InvalidDataException(
                $"UDF descriptor at LBA {lba} has an invalid CRC length ({descriptorCrcLength}).");
        }

        ushort crc = CrcItuT(buffer.AsSpan(16, descriptorCrcLength));
        WriteUInt16LE(buffer, 8, crc);

        byte tagChecksum = 0;

        for (int i = 0; i < 4; i++)
            tagChecksum = unchecked((byte)(tagChecksum + buffer[i]));

        for (int i = 5; i < 16; i++)
            tagChecksum = unchecked((byte)(tagChecksum + buffer[i]));

        buffer[4] = tagChecksum;

        WriteSector(iso, lba, buffer);
    }

    private static ushort ReadUInt16LE(byte[] data, int offset)
    {
        return (ushort)(data[offset] | (data[offset + 1] << 8));
    }

    private static void WriteUInt16LE(byte[] data, int offset, ushort value)
    {
        data[offset] = (byte)(value & 0xFF);
        data[offset + 1] = (byte)(value >> 8);
    }

    // CRC-ITU-T / CRC-CCITT used by UDF descriptor tags.
    // Polynomial 0x1021, initial value 0.
    private static ushort CrcItuT(ReadOnlySpan<byte> data)
    {
        ushort crc = 0;

        foreach (byte value in data)
        {
            crc ^= (ushort)(value << 8);

            for (int bit = 0; bit < 8; bit++)
            {
                crc = (crc & 0x8000) != 0
                    ? (ushort)((crc << 1) ^ 0x1021)
                    : (ushort)(crc << 1);
            }
        }

        return crc;
    }

    private static byte[] GetPayload()
    {
        byte[] compressed = Convert.FromBase64String(PayloadZlibBase64);

        using var input = new MemoryStream(compressed, writable: false);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream(PayloadLength);

        zlib.CopyTo(output);

        byte[] payload = output.ToArray();

        if (payload.Length != PayloadLength)
        {
            throw new InvalidDataException(
                $"Embedded ESR DVD payload has invalid length {payload.Length}; expected {PayloadLength}.");
        }

        string hash = Convert.ToHexString(SHA256.HashData(payload));

        if (!hash.Equals(PayloadSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "Embedded ESR DVD payload failed SHA-256 verification.");
        }

        return payload;
    }
}
