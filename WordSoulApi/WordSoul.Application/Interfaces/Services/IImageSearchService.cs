using WordSoul.Application.DTOs.Assets;

namespace WordSoul.Application.Interfaces.Services;

public interface IImageSearchService
{
    Task<ImageSearchResultDto> SearchAsync(
        string query,
        int limit = 5,
        CancellationToken cancellationToken = default);
}
