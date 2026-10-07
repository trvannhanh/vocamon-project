using System.Buffers.Binary;
using WordSoul.Application.Exceptions;

namespace WordSoul.Application.Models;

/// <summary>Bounded transport: RIFF/WAVE containing mono PCM16 at 16 kHz.</summary>
public sealed record PronunciationPcmAudio(int DataOffset, int DataLength, double DurationMs)
{
    public const int MaxBytes = 2 * 1024 * 1024;

    public static PronunciationPcmAudio Parse(ReadOnlySpan<byte> bytes, string contentType)
    {
        var mime = contentType.Split(';', 2)[0].Trim().ToLowerInvariant();
        if (mime is not ("audio/wav" or "audio/x-wav") || bytes.Length < 44 || bytes.Length > MaxBytes ||
            !bytes[..4].SequenceEqual("RIFF"u8) || !bytes.Slice(8, 4).SequenceEqual("WAVE"u8) ||
            BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(4, 4)) != bytes.Length - 8)
            throw Invalid();

        var hasFormat = false;
        var dataOffset = -1;
        var dataLength = 0;
        var offset = 12;
        while (offset < bytes.Length)
        {
            if (bytes.Length - offset < 8) throw Invalid();
            var size = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(offset + 4, 4));
            if (size > bytes.Length - offset - 8) throw Invalid();
            var length = (int)size;
            var chunk = bytes.Slice(offset + 8, length);
            if (bytes.Slice(offset, 4).SequenceEqual("fmt "u8))
            {
                if (hasFormat || length != 16 ||
                    BinaryPrimitives.ReadUInt16LittleEndian(chunk) != 1 ||
                    BinaryPrimitives.ReadUInt16LittleEndian(chunk.Slice(2)) != 1 ||
                    BinaryPrimitives.ReadUInt32LittleEndian(chunk.Slice(4)) != 16000 ||
                    BinaryPrimitives.ReadUInt32LittleEndian(chunk.Slice(8)) != 32000 ||
                    BinaryPrimitives.ReadUInt16LittleEndian(chunk.Slice(12)) != 2 ||
                    BinaryPrimitives.ReadUInt16LittleEndian(chunk.Slice(14)) != 16)
                    throw Invalid();
                hasFormat = true;
            }
            else if (bytes.Slice(offset, 4).SequenceEqual("data"u8))
            {
                if (!hasFormat || dataOffset >= 0 || length == 0 || length % 2 != 0) throw Invalid();
                dataOffset = offset + 8;
                dataLength = length;
            }
            offset += 8 + length + (length & 1);
            if (offset > bytes.Length) throw Invalid();
        }
        if (!hasFormat || dataOffset < 0) throw Invalid();
        return new(dataOffset, dataLength, dataLength / 32d);
    }

    private static BadRequestException Invalid() => new(
        "Audio must be a complete PCM16 mono 16 kHz WAV with sample data, at most 2 MB.");
}
