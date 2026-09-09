using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Configuration;
using WordSoul.Application.DTOs.Assets;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Infrastructure.ExternalServices;

public sealed class AzureBlobTtsAssetStore : ITtsAssetStore
{
    private readonly BlobContainerClient _container;

    public AzureBlobTtsAssetStore(IConfiguration configuration)
    {
        var connectionString = configuration["AzureStorage:ConnectionString"];
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("AzureStorage:ConnectionString is not configured.");
        var containerName = configuration["AzureStorage:ContainerName"] ?? "vocab-audio";
        _container = new BlobContainerClient(connectionString, containerName);
    }

    public async Task<TtsStoredAsset?> FindAsync(
        string requestChecksum,
        CancellationToken cancellationToken = default)
    {
        var blob = Blob(requestChecksum);
        if (!await blob.ExistsAsync(cancellationToken))
            return null;
        var properties = await blob.GetPropertiesAsync(cancellationToken: cancellationToken);
        properties.Value.Metadata.TryGetValue("audioChecksum", out var audioChecksum);
        properties.Value.Metadata.TryGetValue("providerCode", out var providerCode);
        properties.Value.Metadata.TryGetValue("providerVersion", out var providerVersion);
        return new TtsStoredAsset(
            blob.Uri.AbsoluteUri,
            audioChecksum ?? string.Empty,
            providerCode ?? "unknown",
            providerVersion ?? "unknown");
    }

    public async Task<TtsStoredAsset> StoreIfAbsentAsync(
        string requestChecksum,
        string audioChecksum,
        byte[] audioBytes,
        string providerCode,
        string providerVersion,
        CancellationToken cancellationToken = default)
    {
        await _container.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);
        var blob = Blob(requestChecksum);
        try
        {
            using var stream = new MemoryStream(audioBytes, writable: false);
            await blob.UploadAsync(stream, new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = TtsSynthesisContract.ContentType },
                Metadata = new Dictionary<string, string>
                {
                    ["requestChecksum"] = requestChecksum,
                    ["audioChecksum"] = audioChecksum,
                    ["contractVersion"] = TtsSynthesisContract.Version,
                    ["providerCode"] = providerCode,
                    ["providerVersion"] = providerVersion
                },
                Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All }
            }, cancellationToken);
            return new TtsStoredAsset(blob.Uri.AbsoluteUri, audioChecksum, providerCode, providerVersion);
        }
        catch (RequestFailedException exception) when (exception.Status is 409 or 412)
        {
            return await FindAsync(requestChecksum, cancellationToken)
                ?? throw new InvalidOperationException("Deduplicated TTS asset could not be resolved.");
        }
    }

    private BlobClient Blob(string requestChecksum) =>
        _container.GetBlobClient($"tts/{requestChecksum}.mp3");
}
