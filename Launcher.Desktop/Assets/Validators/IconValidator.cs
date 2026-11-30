using FluentResults;

namespace Launcher.Desktop.Assets.Validators;

/// <summary>
/// Validates instance icon image files using binary signatures and structural checks
/// without any UI or platform-specific imaging dependencies.
/// </summary>
public static class IconValidator
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png",
        ".jpg",
        ".jpeg",
        ".ico",
        ".gif"
    };

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static Result ValidateIconFile(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return Result.Fail("No file selected.");

        if (!File.Exists(filePath))
            return Result.Fail("File does not exist.");

        string extension = Path.GetExtension(filePath);
        if (!SupportedExtensions.Contains(extension))
            return Result.Fail($"Unsupported image format '{extension}'. Supported formats: PNG, JPG, JPEG, ICO, GIF.");

        try
        {
            var info = new FileInfo(filePath);
            if (info.Length == 0)
                return Result.Fail("Image file is empty.");

            if (info.Length > MaxFileSizeBytes)
                return Result.Fail("Image file exceeds the maximum allowed size of 10 MB.");

            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            return extension.ToLowerInvariant() switch
            {
                ".png" => ValidatePng(stream),
                ".jpg" or ".jpeg" => ValidateJpeg(stream),
                ".gif" => ValidateGif(stream),
                ".ico" => ValidateIco(stream),
                _ => Result.Fail("Unsupported image format.")
            };
        }
        catch (Exception ex)
        {
            return Result.Fail($"Failed to read image file: {ex.Message}");
        }
    }

    private static Result ValidatePng(Stream stream)
    {
        if (stream.Length < 33) // 8 sig + 25 IHDR minimum
            return Result.Fail("PNG file is truncated or corrupted.");

        Span<byte> header = stackalloc byte[29];
        if (stream.Read(header) < 29)
            return Result.Fail("PNG file is truncated or corrupted.");

        if (!header[..8].SequenceEqual(PngSignature))
            return Result.Fail("File is not a valid PNG image.");

        // First chunk must be IHDR (length 13)
        uint ihdrLength = ReadUInt32BigEndian(header[8..12]);
        if (ihdrLength != 13 ||
            header[12] != (byte)'I' || header[13] != (byte)'H' ||
            header[14] != (byte)'D' || header[15] != (byte)'R')
        {
            return Result.Fail("PNG file has an invalid IHDR chunk.");
        }

        uint width = ReadUInt32BigEndian(header[16..20]);
        uint height = ReadUInt32BigEndian(header[20..24]);
        if (width == 0 || height == 0 || width > 16384 || height > 16384)
            return Result.Fail("PNG file has invalid image dimensions.");

        // Walk chunks to ensure file is not truncated and terminates with IEND
        stream.Position = 8;
        Span<byte> chunkHeader = stackalloc byte[8];
        bool foundIend = false;
        while (stream.Position + 12 <= stream.Length)
        {
            if (stream.Read(chunkHeader) < 8)
                break;

            uint chunkLength = ReadUInt32BigEndian(chunkHeader[..4]);
            bool isIend = chunkHeader[4] == (byte)'I' && chunkHeader[5] == (byte)'E' &&
                          chunkHeader[6] == (byte)'N' && chunkHeader[7] == (byte)'D';

            long nextPos = stream.Position + chunkLength + 4; // data + CRC
            if (nextPos > stream.Length)
                return Result.Fail("PNG file is truncated or corrupted.");

            stream.Position = nextPos;
            if (isIend)
            {
                foundIend = true;
                break;
            }
        }

        return foundIend
            ? Result.Ok()
            : Result.Fail("PNG file is incomplete (missing IEND chunk).");
    }

    private static Result ValidateJpeg(Stream stream)
    {
        if (stream.Length < 4)
            return Result.Fail("JPEG file is truncated or corrupted.");

        int b0 = stream.ReadByte();
        int b1 = stream.ReadByte();
        if (b0 != 0xFF || b1 != 0xD8)
            return Result.Fail("File is not a valid JPEG image.");

        bool foundSof = false;
        Span<byte> lenBytes = stackalloc byte[2];
        Span<byte> sofData = stackalloc byte[5];

        while (stream.Position < stream.Length)
        {
            int markerPrefix = stream.ReadByte();
            if (markerPrefix != 0xFF)
                break;

            int marker = stream.ReadByte();
            while (marker == 0xFF)
                marker = stream.ReadByte();

            if (marker < 0)
                break;

            // Standalone markers without length
            if (marker == 0xD9) // EOI
                break;
            if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
                continue;

            // Start of Scan: image entropy data follows until EOI
            if (marker == 0xDA)
                break;

            if (stream.Read(lenBytes) < 2)
                return Result.Fail("JPEG file is truncated or corrupted.");

            int segmentLength = (lenBytes[0] << 8) | lenBytes[1];
            if (segmentLength < 2 || stream.Position + segmentLength - 2 > stream.Length)
                return Result.Fail("JPEG file is truncated or corrupted.");

            // SOF0..SOF15 excluding DHT(C4), JPG(C8), DAC(CC)
            if (marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC)
            {
                if (segmentLength < 7 || stream.Read(sofData) < 5)
                    return Result.Fail("JPEG file has an invalid frame header.");

                int height = (sofData[1] << 8) | sofData[2];
                int width = (sofData[3] << 8) | sofData[4];
                if (width <= 0 || height <= 0)
                    return Result.Fail("JPEG file has invalid image dimensions.");

                foundSof = true;
                stream.Position += segmentLength - 2 - 5;
            }
            else
            {
                stream.Position += segmentLength - 2;
            }
        }

        if (!foundSof)
            return Result.Fail("JPEG file is missing frame dimensions.");

        // Verify EOI marker (FF D9) near the end of the file (allowing trailing padding bytes)
        long checkLen = Math.Min(stream.Length, 64);
        stream.Position = stream.Length - checkLen;
        byte[] tail = new byte[checkLen];
        int read = stream.Read(tail, 0, tail.Length);
        bool foundEoi = false;
        for (int i = read - 2; i >= 0; i--)
        {
            if (tail[i] == 0xFF && tail[i + 1] == 0xD9)
            {
                foundEoi = true;
                break;
            }
        }

        return foundEoi
            ? Result.Ok()
            : Result.Fail("JPEG file is incomplete (missing EOI marker).");
    }

    private static Result ValidateGif(Stream stream)
    {
        if (stream.Length < 14)
            return Result.Fail("GIF file is truncated or corrupted.");

        Span<byte> header = stackalloc byte[10];
        if (stream.Read(header) < 10)
            return Result.Fail("GIF file is truncated or corrupted.");

        bool isGif87a = header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
                        header[3] == (byte)'8' && header[4] == (byte)'7' && header[5] == (byte)'a';
        bool isGif89a = header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
                        header[3] == (byte)'8' && header[4] == (byte)'9' && header[5] == (byte)'a';

        if (!isGif87a && !isGif89a)
            return Result.Fail("File is not a valid GIF image.");

        ushort width = (ushort)(header[6] | (header[7] << 8));
        ushort height = (ushort)(header[8] | (header[9] << 8));
        if (width == 0 || height == 0)
            return Result.Fail("GIF file has invalid image dimensions.");

        // Check for GIF trailer byte (0x3B) near the end
        long checkLen = Math.Min(stream.Length, 16);
        stream.Position = stream.Length - checkLen;
        Span<byte> tail = stackalloc byte[(int)checkLen];
        int read = stream.Read(tail);
        for (int i = read - 1; i >= 0; i--)
        {
            if (tail[i] == 0x3B)
                return Result.Ok();
        }

        return Result.Fail("GIF file is incomplete (missing trailer).");
    }

    private static Result ValidateIco(Stream stream)
    {
        if (stream.Length < 22) // 6 header + 16 single directory entry
            return Result.Fail("ICO file is truncated or corrupted.");

        Span<byte> header = stackalloc byte[6];
        if (stream.Read(header) < 6)
            return Result.Fail("ICO file is truncated or corrupted.");

        ushort reserved = (ushort)(header[0] | (header[1] << 8));
        ushort type = (ushort)(header[2] | (header[3] << 8));
        ushort count = (ushort)(header[4] | (header[5] << 8));

        if (reserved != 0 || type != 1 || count == 0)
            return Result.Fail("File is not a valid ICO image.");

        if (stream.Length < 6 + count * 16L)
            return Result.Fail("ICO file is truncated or corrupted.");

        Span<byte> entry = stackalloc byte[16];
        for (int i = 0; i < count; i++)
        {
            if (stream.Read(entry) < 16)
                return Result.Fail("ICO file is truncated or corrupted.");

            uint bytesInRes = ReadUInt32LittleEndian(entry[8..12]);
            uint imageOffset = ReadUInt32LittleEndian(entry[12..16]);

            if (bytesInRes == 0 || imageOffset + (long)bytesInRes > stream.Length)
                return Result.Fail("ICO file contains corrupted image entry offsets.");
        }

        return Result.Ok();
    }

    private static uint ReadUInt32BigEndian(ReadOnlySpan<byte> bytes) =>
        ((uint)bytes[0] << 24) | ((uint)bytes[1] << 16) | ((uint)bytes[2] << 8) | bytes[3];

    private static uint ReadUInt32LittleEndian(ReadOnlySpan<byte> bytes) =>
        bytes[0] | ((uint)bytes[1] << 8) | ((uint)bytes[2] << 16) | ((uint)bytes[3] << 24);
}
