using Microsoft.AspNetCore.Http;

namespace WordSoul.Application.Interfaces.Services
{
    public interface IUploadAssetsService
    {
        // Tải lên hình ảnh và trả về URL và PublicId của hình ảnh đã tải lên
        Task<(string? Url, string? PublicId)> UploadImageAsync(IFormFile file, string folder);
        Task<ManagedImageUploadResult> UploadManagedImageAsync(
            IFormFile file,
            string folder,
            CancellationToken cancellationToken = default);
        Task<ManagedImageUploadResult> UploadManagedImageAsync(
            IFormFile file,
            string folder,
            ManagedImageUploadOptions options,
            CancellationToken cancellationToken = default);
        Task<(string Url, string PublicId)> UploadGeneratedMediaAsync(
            byte[] bytes,
            string fileName,
            string folder,
            bool isAudio = false,
            CancellationToken cancellationToken = default);
        Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default);
    }

    public sealed record ManagedImageUploadOptions(
        bool RemoveBackground = false,
        int BackgroundTolerance = 28);

    public sealed record ManagedImageUploadResult(
        string Url,
        string PublicId,
        string ContentType,
        long SizeBytes,
        string Sha256);
}
