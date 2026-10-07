using System.Buffers.Binary;
using FluentAssertions;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Models;

namespace WordSoul.Tests.Services;

public class PronunciationPcmAudioTests
{
    public static byte[] Wave(int durationMs = 1000)
    {
        var bytes = new byte[44 + durationMs * 32];
        "RIFF"u8.CopyTo(bytes); "WAVE"u8.CopyTo(bytes.AsSpan(8));
        "fmt "u8.CopyTo(bytes.AsSpan(12)); "data"u8.CopyTo(bytes.AsSpan(36));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), (uint)bytes.Length - 8);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(20), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(22), 1);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(24), 16000);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(28), 32000);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(32), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(34), 16);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(40), (uint)bytes.Length - 44);
        return bytes;
    }

    [Fact]
    public void ValidWave_ReturnsOnlyPcmRangeAndActualDuration()
    {
        var result = PronunciationPcmAudio.Parse(Wave(1350), "audio/wav; charset=binary");
        result.Should().Be(new PronunciationPcmAudio(44, 43200, 1350));
    }

    [Theory]
    [InlineData("header")]
    [InlineData("empty-data")]
    [InlineData("truncated")]
    [InlineData("bad-riff-size")]
    [InlineData("oversized-chunk")]
    [InlineData("stereo")]
    [InlineData("sample-rate")]
    [InlineData("float")]
    [InlineData("odd-data")]
    public void InvalidWave_IsRejected(string fault)
    {
        var bytes = Wave();
        switch (fault)
        {
            case "header": bytes = bytes[..44]; break;
            case "empty-data": bytes = Wave(0); break;
            case "truncated": bytes = bytes[..^2]; break;
            case "bad-riff-size": bytes[4] = 0; break;
            case "oversized-chunk": BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(40), uint.MaxValue); break;
            case "stereo": bytes[22] = 2; break;
            case "sample-rate": bytes[24] = 0; break;
            case "float": bytes[20] = 3; break;
            case "odd-data": BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(40), 31999); break;
        }
        var act = () => PronunciationPcmAudio.Parse(bytes, "audio/wav");
        act.Should().Throw<BadRequestException>();
    }
}
