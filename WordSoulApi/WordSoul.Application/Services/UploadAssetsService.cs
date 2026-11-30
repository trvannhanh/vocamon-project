using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Exceptions;

namespace WordSoul.Application.Services
{
    public class UploadAssetsService : IUploadAssetsService
    {
        private readonly Cloudinary _cloudinary;
        private readonly ILogger<UploadAssetsService> _logger;  

        public UploadAssetsService(Cloudinary cloudinary, ILogger<UploadAssetsService> logger)
        {
            _cloudinary = cloudinary;
            _logger = logger;
        }

        // Phương thức tải lên tệp và trả về URL của tệp đã tải lên
        public async Task<(string? Url, string? PublicId)> UploadImageAsync(IFormFile file, string folder)
        {
            if (file == null || file.Length == 0)
            {
                _logger.LogWarning("No file provided for upload.");
                return (null, null);
            }

            try
            {
                using var stream = file.OpenReadStream();
                var uploadParams = new ImageUploadParams
                {
                    File = new FileDescription(file.FileName, stream),
                    Folder = folder,
                    UseFilename = true,
                    UniqueFilename = true,
                    Overwrite = false
                };

                var uploadResult = await _cloudinary.UploadAsync(uploadParams);
                if (uploadResult.StatusCode != System.Net.HttpStatusCode.OK)
                {
                    _logger.LogError("Image upload failed: {Error}", uploadResult.Error?.Message);
                    throw new Exception($"Image upload failed: {uploadResult.Error?.Message}");
                }

                _logger.LogInformation("Image uploaded successfully: {Url}", uploadResult.SecureUrl);
                return (uploadResult.SecureUrl.ToString(), uploadResult.PublicId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading image to Cloudinary.");
                throw;
            }
        }

        public async Task<ManagedImageUploadResult> UploadManagedImageAsync(
            IFormFile file,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var validated = await ImageUploadValidationPolicy.ValidateAsync(file, cancellationToken);
            try
            {
                await using var stream = file.OpenReadStream();
                var uploadParams = new ImageUploadParams
                {
                    File = new FileDescription($"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}", stream),
                    Folder = folder,
                    UseFilename = false,
                    UniqueFilename = true,
                    Overwrite = false
                };
                var result = await _cloudinary.UploadAsync(uploadParams);
                if (result.StatusCode != System.Net.HttpStatusCode.OK || result.SecureUrl is null ||
                    string.IsNullOrWhiteSpace(result.PublicId))
                {
                    _logger.LogError("Managed image upload failed with status {StatusCode}.", result.StatusCode);
                    throw new PetImageException(ErrorCodes.PetImageUploadFailed, "The image provider rejected the upload.");
                }

                return new ManagedImageUploadResult(
                    result.SecureUrl.ToString(), result.PublicId, validated.ContentType,
                    validated.SizeBytes, validated.Sha256);
            }
            catch (PetImageException)
            {
                throw;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "Managed image upload failed due to {ExceptionType}.",
                    ex.GetType().Name);
                throw new PetImageException(
                    ErrorCodes.PetImageUploadFailed,
                    "The image provider could not complete the upload.");
            }
        }

        public async Task<(string Url, string PublicId)> UploadGeneratedMediaAsync(
            byte[] bytes,
            string fileName,
            string folder,
            bool isAudio = false,
            CancellationToken cancellationToken = default)
        {
            if (bytes is null || bytes.Length == 0)
                throw new ArgumentException("Generated media bytes cannot be empty.", nameof(bytes));

            cancellationToken.ThrowIfCancellationRequested();
            await using var stream = new MemoryStream(bytes, writable: false);
            var safeName = string.IsNullOrWhiteSpace(fileName)
                ? $"{Guid.NewGuid():N}{(isAudio ? ".mp3" : ".png")}"
                : fileName;

            UploadResult result = isAudio
                ? await _cloudinary.UploadAsync(new VideoUploadParams
                {
                    File = new FileDescription(safeName, stream),
                    Folder = folder,
                    UseFilename = false,
                    UniqueFilename = true,
                    Overwrite = false
                }, cancellationToken)
                : await _cloudinary.UploadAsync(new ImageUploadParams
                {
                    File = new FileDescription(safeName, stream),
                    Folder = folder,
                    UseFilename = false,
                    UniqueFilename = true,
                    Overwrite = false
                }, cancellationToken);

            if (result.StatusCode != System.Net.HttpStatusCode.OK || result.SecureUrl is null ||
                string.IsNullOrWhiteSpace(result.PublicId))
            {
                _logger.LogError("Generated media upload failed with status {StatusCode}: {Error}",
                    result.StatusCode, result.Error?.Message);
                throw new InvalidOperationException($"Media provider rejected upload ({result.StatusCode}).");
            }

            return (result.SecureUrl.ToString(), result.PublicId);
        }

        public async Task DeleteImageAsync(string publicId, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await _cloudinary.DestroyAsync(new DeletionParams(publicId)
            {
                ResourceType = ResourceType.Image,
                Invalidate = true
            });
            if (!string.Equals(result.Result, "ok", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(result.Result, "not found", StringComparison.OrdinalIgnoreCase))
                throw new PetImageException(
                    ErrorCodes.PetImageUploadFailed,
                    "The uploaded image could not be cleaned up.");
        }
    }
}
