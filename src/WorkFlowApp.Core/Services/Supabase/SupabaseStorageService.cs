using SupabaseClient = global::Supabase.Client;
using WorkFlowApp.Core.Services.Interfaces;

namespace WorkFlowApp.Core.Services.Supabase;

public class SupabaseStorageService : IStorageService
{
    private readonly SupabaseClient _client;

    public SupabaseStorageService(SupabaseClient client)
    {
        _client = client;
    }

    public async Task<string> UploadAsync(string bucket, string path, byte[] data, string? contentType = null)
    {
        var options = new global::Supabase.Storage.FileOptions { Upsert = true };
        if (!string.IsNullOrEmpty(contentType))
            options.ContentType = contentType;

        await _client.Storage.From(bucket).Upload(data, path, options);
        return GetPublicUrl(bucket, path);
    }

    public async Task<string> UploadFileAsync(string bucket, string path, string localFilePath, string? contentType = null)
    {
        var options = new global::Supabase.Storage.FileOptions { Upsert = true };
        if (!string.IsNullOrEmpty(contentType))
            options.ContentType = contentType;

        await _client.Storage.From(bucket).Upload(localFilePath, path, options);
        return GetPublicUrl(bucket, path);
    }

    public Task<byte[]> DownloadAsync(string bucket, string path)
        => _client.Storage.From(bucket).Download(path, (EventHandler<float>?)null);

    public Task DownloadToFileAsync(string bucket, string path, string localFilePath)
        => _client.Storage.From(bucket).Download(path, localFilePath, (EventHandler<float>?)null);

    public string GetPublicUrl(string bucket, string path)
        => _client.Storage.From(bucket).GetPublicUrl(path);

    public async Task<string> GetSignedUrlAsync(string bucket, string path, int expiresInSeconds = 3600)
        => await _client.Storage.From(bucket).CreateSignedUrl(path, expiresInSeconds);
}
