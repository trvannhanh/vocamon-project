using System.Security.Cryptography;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.PixelFormats;
using WordSoul.Application.Exceptions;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.Services;

/// <summary>
/// Removes flat border-connected backgrounds via 4-connected BFS flood-fill
/// while preserving enclosed interior regions (e.g., white eyes or highlights).
/// </summary>
public sealed class ImageSharpBackgroundRemovalService : IImageBackgroundRemovalService
{
    public const int MaxDimension = 4096;
    public const int MaxFrames = 64;
    private const byte TransparentAlphaThreshold = 16;

    public async Task<BackgroundRemovedImageResult> RemoveBackgroundAsync(
        Stream imageStream,
        string fileName,
        string contentType,
        int tolerance = 28,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(imageStream);
        var effectiveTolerance = Math.Clamp(tolerance, 0, 128);

        await using var buffer = new MemoryStream();
        await imageStream.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length == 0)
            throw new PetImageException(ErrorCodes.PetImageInvalid, "Image stream is empty.");

        buffer.Position = 0;
        ImageInfo? info;
        try
        {
            info = await Image.IdentifyAsync(buffer, cancellationToken);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException)
        {
            throw new PetImageException(
                ErrorCodes.PetImageInvalid,
                "The uploaded image could not be decoded for background removal.");
        }

        if (info is null ||
            info.Width <= 0 ||
            info.Height <= 0 ||
            info.Width > MaxDimension ||
            info.Height > MaxDimension ||
            info.FrameMetadataCollection.Count > MaxFrames)
        {
            throw new PetImageException(
                ErrorCodes.PetImageInvalid,
                $"Image dimensions or frame count exceed background removal limits ({MaxDimension}x{MaxDimension}, max {MaxFrames} frames).");
        }

        buffer.Position = 0;
        using Image<Rgba32> image = await LoadRgbaImageAsync(buffer, cancellationToken);

        foreach (var frame in image.Frames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RemoveBorderBackgroundFromFrame(frame, effectiveTolerance);
        }

        await using var output = new MemoryStream();
        var isMultiFrame = image.Frames.Count > 1;
        string outputContentType;
        string outputExtension;

        if (isMultiFrame && string.Equals(contentType, "image/gif", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var frame in image.Frames)
            {
                frame.Metadata.GetGifMetadata().DisposalMethod = GifDisposalMethod.RestoreToBackground;
            }

            await image.SaveAsGifAsync(
                output,
                new GifEncoder { ColorTableMode = GifColorTableMode.Local },
                cancellationToken);
            outputContentType = "image/gif";
            outputExtension = ".gif";
        }
        else if (isMultiFrame && string.Equals(contentType, "image/webp", StringComparison.OrdinalIgnoreCase))
        {
            await image.SaveAsWebpAsync(
                output,
                new WebpEncoder { FileFormat = WebpFileFormatType.Lossless },
                cancellationToken);
            outputContentType = "image/webp";
            outputExtension = ".webp";
        }
        else
        {
            await image.SaveAsPngAsync(
                output,
                new PngEncoder
                {
                    ColorType = PngColorType.RgbWithAlpha,
                    CompressionLevel = PngCompressionLevel.BestCompression
                },
                cancellationToken);
            outputContentType = "image/png";
            outputExtension = ".png";
        }

        var outputBytes = output.ToArray();
        var baseName = Path.GetFileNameWithoutExtension(string.IsNullOrWhiteSpace(fileName) ? "pet-image" : fileName);
        if (string.IsNullOrWhiteSpace(baseName))
            baseName = "pet-image";

        var sha256 = Convert.ToHexString(SHA256.HashData(outputBytes)).ToLowerInvariant();
        return new BackgroundRemovedImageResult(
            outputBytes,
            $"{baseName}{outputExtension}",
            outputContentType,
            sha256);
    }

    private static async Task<Image<Rgba32>> LoadRgbaImageAsync(
        MemoryStream buffer,
        CancellationToken cancellationToken)
    {
        try
        {
            return await Image.LoadAsync<Rgba32>(buffer, cancellationToken);
        }
        catch (Exception ex) when (ex is UnknownImageFormatException or InvalidImageContentException)
        {
            throw new PetImageException(
                ErrorCodes.PetImageInvalid,
                "The uploaded image could not be decoded for background removal.");
        }
    }

    private static void RemoveBorderBackgroundFromFrame(ImageFrame<Rgba32> frame, int tolerance)
    {
        var width = frame.Width;
        var height = frame.Height;
        if (width <= 0 || height <= 0)
            return;

        frame.ProcessPixelRows(accessor =>
        {
            var topRow = accessor.GetRowSpan(0);
            var bottomRow = accessor.GetRowSpan(height - 1);

            ReadOnlySpan<Rgba32> corners =
            [
                topRow[0],
                topRow[width - 1],
                bottomRow[0],
                bottomRow[width - 1]
            ];

            // Keep existing alpha untouched if all 4 corners are already transparent.
            var allCornersTransparent = true;
            for (var i = 0; i < corners.Length; i++)
            {
                if (corners[i].A >= TransparentAlphaThreshold)
                {
                    allCornersTransparent = false;
                    break;
                }
            }

            if (allCornersTransparent)
                return;

            var targetBg = SelectBackgroundColor(corners, tolerance);

            var visited = new bool[width * height];
            var queue = new Queue<int>(Math.Min(width * height, (width + height) * 2));

            for (var x = 0; x < width; x++)
            {
                TryEnqueue(accessor, x, 0, width, targetBg, tolerance, visited, queue);
                if (height > 1)
                    TryEnqueue(accessor, x, height - 1, width, targetBg, tolerance, visited, queue);
            }

            for (var y = 1; y < height - 1; y++)
            {
                TryEnqueue(accessor, 0, y, width, targetBg, tolerance, visited, queue);
                if (width > 1)
                    TryEnqueue(accessor, width - 1, y, width, targetBg, tolerance, visited, queue);
            }

            while (queue.Count > 0)
            {
                var idx = queue.Dequeue();
                var cy = idx / width;
                var cx = idx - (cy * width);

                accessor.GetRowSpan(cy)[cx] = new Rgba32(0, 0, 0, 0);

                if (cx > 0) TryEnqueue(accessor, cx - 1, cy, width, targetBg, tolerance, visited, queue);
                if (cx + 1 < width) TryEnqueue(accessor, cx + 1, cy, width, targetBg, tolerance, visited, queue);
                if (cy > 0) TryEnqueue(accessor, cx, cy - 1, width, targetBg, tolerance, visited, queue);
                if (cy + 1 < height) TryEnqueue(accessor, cx, cy + 1, width, targetBg, tolerance, visited, queue);
            }
        });
    }

    private static void TryEnqueue(
        PixelAccessor<Rgba32> accessor,
        int x,
        int y,
        int width,
        Rgba32 targetBg,
        int tolerance,
        bool[] visited,
        Queue<int> queue)
    {
        var idx = y * width + x;
        if (visited[idx])
            return;

        var pixel = accessor.GetRowSpan(y)[x];
        if (pixel.A < TransparentAlphaThreshold || IsWithinTolerance(pixel, targetBg, tolerance))
        {
            visited[idx] = true;
            queue.Enqueue(idx);
        }
    }

    private static Rgba32 SelectBackgroundColor(ReadOnlySpan<Rgba32> corners, int tolerance)
    {
        var bestCorner = default(Rgba32);
        var bestScore = -1;

        for (var i = 0; i < corners.Length; i++)
        {
            if (corners[i].A < TransparentAlphaThreshold)
                continue;

            var score = 0;
            for (var j = 0; j < corners.Length; j++)
            {
                if (corners[j].A >= TransparentAlphaThreshold &&
                    IsWithinTolerance(corners[i], corners[j], tolerance))
                {
                    score++;
                }
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestCorner = corners[i];
            }
        }

        return bestCorner;
    }

    private static bool IsWithinTolerance(Rgba32 pixel, Rgba32 target, int tolerance) =>
        Math.Abs(pixel.R - target.R) <= tolerance &&
        Math.Abs(pixel.G - target.G) <= tolerance &&
        Math.Abs(pixel.B - target.B) <= tolerance;
}
