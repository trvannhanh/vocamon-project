namespace WordSoul.Application.Interfaces.Services;

public sealed record BackgroundRemovedImageResult(
    byte[] Bytes,
    string FileName,
    string ContentType,
    string Sha256);

public interface IImageBackgroundRemovalService
{
    Task<BackgroundRemovedImageResult> RemoveBackgroundAsync(
        Stream imageStream,
        string fileName,
        string contentType,
        int tolerance = 28,
        CancellationToken cancellationToken = default);
}
