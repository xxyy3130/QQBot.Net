using System.Buffers.Binary;
using System.Net.Mime;

namespace QQBot.Rest;

internal readonly record struct ImageFileInfo(string ContentType, string Extension, int Width, int Height)
{
    private static ReadOnlySpan<byte> PngSignature => [137, 80, 78, 71, 13, 10, 26, 10];

    public static ImageFileInfo Parse(ReadOnlySpan<byte> image)
    {
        if (TryReadPng(image, out ImageFileInfo png))
            return png;
        if (TryReadJpeg(image, out ImageFileInfo jpeg))
            return jpeg;
        if (TryReadGif(image, out ImageFileInfo gif))
            return gif;
        if (TryReadWebP(image, out ImageFileInfo webp))
            return webp;

        throw new InvalidDataException("The image format is unsupported or its dimensions could not be read.");
    }

    public string NormalizeFileName(string fileName)
    {
        string extension = Path.GetExtension(fileName);
        bool matches = Extension switch
        {
            ".jpg" => extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase),
            _ => extension.Equals(Extension, StringComparison.OrdinalIgnoreCase)
        };
        return matches ? fileName : Path.ChangeExtension(fileName, Extension);
    }

    private static bool TryReadPng(ReadOnlySpan<byte> image, out ImageFileInfo info)
    {
        info = default;
        if (image.Length < 24
            || !image[..8].SequenceEqual(PngSignature)
            || !image[12..16].SequenceEqual("IHDR"u8))
            return false;

        uint width = BinaryPrimitives.ReadUInt32BigEndian(image[16..20]);
        uint height = BinaryPrimitives.ReadUInt32BigEndian(image[20..24]);
        return TryCreate(MediaTypeNames.Image.Png, ".png", width, height, out info);
    }

    private static bool TryReadJpeg(ReadOnlySpan<byte> image, out ImageFileInfo info)
    {
        info = default;
        if (image.Length < 4 || image[0] != 0xff || image[1] != 0xd8)
            return false;

        int offset = 2;
        while (offset < image.Length)
        {
            if (image[offset++] != 0xff)
                return false;

            while (offset < image.Length && image[offset] == 0xff)
                offset++;
            if (offset >= image.Length)
                return false;

            byte marker = image[offset++];
            if (marker is 0xd9 or 0xda)
                return false;
            if (marker == 0x01 || marker is >= 0xd0 and <= 0xd7)
                continue;
            if (offset > image.Length - 2)
                return false;

            int segmentLength = BinaryPrimitives.ReadUInt16BigEndian(image[offset..]);
            if (segmentLength < 2 || segmentLength > image.Length - offset)
                return false;

            if (IsStartOfFrame(marker))
            {
                if (segmentLength < 7)
                    return false;

                uint height = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 3)..]);
                uint width = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 5)..]);
                return TryCreate(MediaTypeNames.Image.Jpeg, ".jpg", width, height, out info);
            }

            offset += segmentLength;
        }

        return false;
    }

    private static bool TryReadGif(ReadOnlySpan<byte> image, out ImageFileInfo info)
    {
        info = default;
        if (image.Length < 10
            || !(image[..6].SequenceEqual("GIF87a"u8) || image[..6].SequenceEqual("GIF89a"u8)))
            return false;

        uint width = BinaryPrimitives.ReadUInt16LittleEndian(image[6..]);
        uint height = BinaryPrimitives.ReadUInt16LittleEndian(image[8..]);
        return TryCreate(MediaTypeNames.Image.Gif, ".gif", width, height, out info);
    }

    private static bool TryReadWebP(ReadOnlySpan<byte> image, out ImageFileInfo info)
    {
        info = default;
        if (image.Length < 12
            || !image[..4].SequenceEqual("RIFF"u8)
            || !image[8..12].SequenceEqual("WEBP"u8))
            return false;

        int offset = 12;
        while (offset <= image.Length - 8)
        {
            ReadOnlySpan<byte> chunkType = image.Slice(offset, 4);
            uint chunkLength = BinaryPrimitives.ReadUInt32LittleEndian(image[(offset + 4)..]);
            int dataOffset = offset + 8;
            if (chunkLength > int.MaxValue || chunkLength > image.Length - dataOffset)
                return false;

            ReadOnlySpan<byte> data = image.Slice(dataOffset, (int)chunkLength);
            if (chunkType.SequenceEqual("VP8X"u8) && data.Length >= 10)
            {
                uint width = ReadUInt24LittleEndian(data[4..7]) + 1;
                uint height = ReadUInt24LittleEndian(data[7..10]) + 1;
                return TryCreate(MediaTypeNames.Image.Webp, ".webp", width, height, out info);
            }

            if (chunkType.SequenceEqual("VP8L"u8) && data.Length >= 5 && data[0] == 0x2f)
            {
                uint width = 1u + (uint)data[1] + (((uint)data[2] & 0x3f) << 8);
                uint height = 1u + (((uint)data[2] & 0xc0) >> 6)
                    + ((uint)data[3] << 2)
                    + (((uint)data[4] & 0x0f) << 10);
                return TryCreate(MediaTypeNames.Image.Webp, ".webp", width, height, out info);
            }

            if (chunkType.SequenceEqual("VP8 "u8) && data.Length >= 10
                && data[3] == 0x9d && data[4] == 0x01 && data[5] == 0x2a)
            {
                uint width = (uint)(BinaryPrimitives.ReadUInt16LittleEndian(data[6..]) & 0x3fff);
                uint height = (uint)(BinaryPrimitives.ReadUInt16LittleEndian(data[8..]) & 0x3fff);
                return TryCreate(MediaTypeNames.Image.Webp, ".webp", width, height, out info);
            }

            long nextOffset = (long)dataOffset + chunkLength + (chunkLength & 1);
            if (nextOffset > image.Length)
                return false;
            offset = (int)nextOffset;
        }

        return false;
    }

    private static bool IsStartOfFrame(byte marker) =>
        marker is 0xc0 or 0xc1 or 0xc2 or 0xc3
            or 0xc5 or 0xc6 or 0xc7
            or 0xc9 or 0xca or 0xcb
            or 0xcd or 0xce or 0xcf;

    private static uint ReadUInt24LittleEndian(ReadOnlySpan<byte> value) =>
        (uint)(value[0] | (value[1] << 8) | (value[2] << 16));

    private static bool TryCreate(string contentType, string extension, uint width, uint height,
        out ImageFileInfo info)
    {
        info = default;
        if (width is 0 or > int.MaxValue || height is 0 or > int.MaxValue)
            return false;

        info = new ImageFileInfo(contentType, extension, (int)width, (int)height);
        return true;
    }
}
