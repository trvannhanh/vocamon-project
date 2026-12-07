using FluentAssertions;
using Microsoft.AspNetCore.Http;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Services;

namespace WordSoul.Tests.Services;

public class ImageUploadValidationPolicyTests
{
    [Fact]
    public async Task Validate_PngWithMatchingMime_ReturnsChecksum()
    {
        var file = File(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, 1, 2, 3, 4 }, "pet.png", "image/png");

        var result = await ImageUploadValidationPolicy.ValidateAsync(file);

        result.ContentType.Should().Be("image/png");
        result.Sha256.Should().HaveLength(64);
    }

    [Fact]
    public async Task Validate_SpoofedMime_IsRejected()
    {
        var file = File("not a png"u8.ToArray(), "pet.png", "image/png");

        var act = () => ImageUploadValidationPolicy.ValidateAsync(file);

        var error = await act.Should().ThrowAsync<PetImageException>();
        error.Which.Code.Should().Be(ErrorCodes.PetImageInvalid);
    }

    [Fact]
    public async Task Validate_TwoPointFiveMegabytesPng_IsAccepted()
    {
        var bytes = new byte[(int)(2.5 * 1024 * 1024)];
        new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }.CopyTo(bytes, 0);
        var file = File(bytes, "pet.png", "image/png");

        var result = await ImageUploadValidationPolicy.ValidateAsync(file);

        result.ContentType.Should().Be("image/png");
        result.SizeBytes.Should().Be(bytes.Length);
    }

    [Fact]
    public async Task Validate_OverThreeMegabytes_IsRejectedBeforeContentRead()
    {
        var file = File(new byte[ImageUploadValidationPolicy.MaxBytes + 1], "pet.png", "image/png");

        var act = () => ImageUploadValidationPolicy.ValidateAsync(file);

        var error = await act.Should().ThrowAsync<PetImageException>();
        error.Which.Message.Should().Contain("3 MB");
    }

    private static IFormFile File(byte[] bytes, string name, string contentType) =>
        new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
}
