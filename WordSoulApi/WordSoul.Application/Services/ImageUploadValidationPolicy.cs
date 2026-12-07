using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using WordSoul.Application.Exceptions;

namespace WordSoul.Application.Services;

public static class ImageUploadValidationPolicy
{
    public const long MaxBytes = 3 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> MimeByExtension =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".webp"] = "image/webp",
            [".gif"] = "image/gif"
        };

    public static async Task<ValidatedImage> ValidateAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        if (file.Length <= 0 || file.Length > MaxBytes)
            throw Invalid("Image must be between 1 byte and 3 MB.");

        var fileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(fileName);
        if (fileName != file.FileName || !MimeByExtension.TryGetValue(extension, out var expectedMime) ||
            !string.Equals(expectedMime, file.ContentType, StringComparison.OrdinalIgnoreCase))
            throw Invalid("Image filename, extension, or MIME type is invalid.");

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(), cancellationToken);
        if (!MatchesMagicBytes(expectedMime, header, read))
            throw Invalid("Image MIME type does not match its content signature.");

        await using var hashStream = file.OpenReadStream();
        var sha256 = Convert.ToHexString(await SHA256.HashDataAsync(hashStream, cancellationToken))
            .ToLowerInvariant();
        return new ValidatedImage(expectedMime, file.Length, sha256);
    }

    private static bool MatchesMagicBytes(string mime, byte[] bytes, int length) => mime switch
    {
        "image/png" => length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(
            new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }),
        "image/jpeg" => length >= 3 && bytes[0] == 0xff && bytes[1] == 0xd8 && bytes[2] == 0xff,
        "image/webp" => length >= 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                         bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8),
        "image/gif" => length >= 6 &&
                        (bytes.AsSpan(0, 6).SequenceEqual("GIF87a"u8) ||
                         bytes.AsSpan(0, 6).SequenceEqual("GIF89a"u8)),
        _ => false
    };

    private static PetImageException Invalid(string message) =>
        new(ErrorCodes.PetImageInvalid, message);
}

public sealed record ValidatedImage(string ContentType, long SizeBytes, string Sha256);
