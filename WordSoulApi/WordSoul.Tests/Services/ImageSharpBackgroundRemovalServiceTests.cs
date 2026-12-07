using System.Security.Cryptography;
using FluentAssertions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using WordSoul.Application.Exceptions;
using WordSoul.Infrastructure.Services;

namespace WordSoul.Tests.Services;

public class ImageSharpBackgroundRemovalServiceTests
{
    private readonly ImageSharpBackgroundRemovalService _service = new();

    [Fact]
    public async Task RemoveBackground_FlatMagentaPng_RemovesOuterBackgroundAndPreservesEnclosedPixels()
    {
        var magenta = new Rgba32(255, 0, 255, 255);
        var outline = new Rgba32(40, 30, 50, 255);
        var innerMagentaLike = new Rgba32(255, 0, 255, 255); // Enclosed interior region sharing bg color

        using var input = new Image<Rgba32>(10, 10, magenta);
        for (var y = 2; y <= 7; y++)
        {
            for (var x = 2; x <= 7; x++)
            {
                input[x, y] = (x is 4 or 5 && y is 4 or 5) ? innerMagentaLike : outline;
            }
        }

        await using var stream = new MemoryStream();
        await input.SaveAsPngAsync(stream);
        stream.Position = 0;

        var result = await _service.RemoveBackgroundAsync(stream, "inkowl.png", "image/png");

        result.ContentType.Should().Be("image/png");
        result.FileName.Should().Be("inkowl.png");
        result.Sha256.Should().Be(Convert.ToHexString(SHA256.HashData(result.Bytes)).ToLowerInvariant());

        using var output = Image.Load<Rgba32>(result.Bytes);
        output[0, 0].A.Should().Be(0);
        output[9, 9].A.Should().Be(0);
        output[2, 2].A.Should().Be(255);
        output[4, 4].A.Should().Be(255); // Enclosed pixel must NOT be punched through
    }

    [Fact]
    public async Task RemoveBackground_JpegWithWhiteBackground_ConvertsToTransparentPng()
    {
        var white = new Rgba32(255, 255, 255, 255);
        var blue = new Rgba32(30, 90, 210, 255);

        using var input = new Image<Rgba32>(16, 16, white);
        for (var y = 4; y <= 11; y++)
        {
            for (var x = 4; x <= 11; x++)
            {
                input[x, y] = blue;
            }
        }

        await using var stream = new MemoryStream();
        await input.SaveAsJpegAsync(stream);
        stream.Position = 0;

        var result = await _service.RemoveBackgroundAsync(stream, "photo.jpg", "image/jpeg");

        result.ContentType.Should().Be("image/png");
        result.FileName.Should().Be("photo.png");

        using var output = Image.Load<Rgba32>(result.Bytes);
        output[0, 0].A.Should().Be(0);
        output[8, 8].A.Should().Be(255);
    }

    [Fact]
    public async Task RemoveBackground_AlreadyTransparentCorners_LeavesExistingAlphaIntact()
    {
        var transparent = new Rgba32(0, 0, 0, 0);
        var green = new Rgba32(40, 180, 75, 255);

        using var input = new Image<Rgba32>(8, 8, transparent);
        input[3, 3] = green;
        input[4, 0] = green; // Opaque pixel touching top edge must stay intact because corners are transparent

        await using var stream = new MemoryStream();
        await input.SaveAsPngAsync(stream);
        stream.Position = 0;

        var result = await _service.RemoveBackgroundAsync(stream, "already-transparent.png", "image/png");

        using var output = Image.Load<Rgba32>(result.Bytes);
        output[0, 0].A.Should().Be(0);
        output[3, 3].A.Should().Be(255);
        output[4, 0].A.Should().Be(255);
    }

    [Fact]
    public async Task RemoveBackground_OneCornerCoveredBySubject_UsesMajorityCornerBackgroundColor()
    {
        var bg = new Rgba32(245, 240, 225, 255);
        var subject = new Rgba32(180, 45, 45, 255);

        using var input = new Image<Rgba32>(10, 10, bg);
        // Cover top-left corner (0,0) with subject pixel while other 3 corners remain bg
        input[0, 0] = subject;
        input[1, 0] = subject;
        input[0, 1] = subject;
        input[5, 5] = subject;

        await using var stream = new MemoryStream();
        await input.SaveAsPngAsync(stream);
        stream.Position = 0;

        var result = await _service.RemoveBackgroundAsync(stream, "corner-touch.png", "image/png");

        using var output = Image.Load<Rgba32>(result.Bytes);
        output[9, 9].A.Should().Be(0);
        output[9, 0].A.Should().Be(0);
        output[0, 9].A.Should().Be(0);
        output[0, 0].A.Should().Be(255);
        output[5, 5].A.Should().Be(255);
    }

    [Fact]
    public async Task RemoveBackground_AnimatedGif_PreservesAllFramesAndRemovesBackground()
    {
        var magenta = new Rgba32(255, 0, 255, 255);
        var body = new Rgba32(20, 120, 200, 255);

        using var gif = new Image<Rgba32>(8, 8, magenta);
        gif[4, 4] = body;

        using var secondFrameImage = new Image<Rgba32>(8, 8, magenta);
        secondFrameImage[4, 3] = body;
        gif.Frames.AddFrame(secondFrameImage.Frames.RootFrame);

        await using var stream = new MemoryStream();
        await gif.SaveAsGifAsync(stream);
        stream.Position = 0;

        var result = await _service.RemoveBackgroundAsync(stream, "idle.gif", "image/gif");

        result.ContentType.Should().Be("image/gif");
        result.FileName.Should().Be("idle.gif");

        using var output = Image.Load<Rgba32>(result.Bytes);
        output.Frames.Count.Should().Be(2);
        output.Frames[0][0, 0].A.Should().Be(0);
        output.Frames[0][4, 4].A.Should().Be(255);
        output.Frames[1][0, 0].A.Should().Be(0);
        output.Frames[1][4, 3].A.Should().Be(255);
    }

    [Fact]
    public async Task RemoveBackground_CorruptedBytes_ThrowsPetImageInvalid()
    {
        await using var stream = new MemoryStream([1, 2, 3, 4, 5, 6, 7, 8]);

        var act = () => _service.RemoveBackgroundAsync(stream, "broken.png", "image/png");

        var error = await act.Should().ThrowAsync<PetImageException>();
        error.Which.Code.Should().Be(ErrorCodes.PetImageInvalid);
    }
}
