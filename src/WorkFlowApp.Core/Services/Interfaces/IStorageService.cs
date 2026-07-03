namespace WorkFlowApp.Core.Services.Interfaces;

/// <summary>
/// Uploads/downloads files to/from Supabase Storage buckets
/// (inspection-documents, inspection-photos, document-templates).
/// </summary>
public interface IStorageService
{
    /// <summary>Uploads raw bytes to <paramref name="bucket"/> at <paramref name="path"/>, overwriting if present. Returns the public URL.</summary>
    Task<string> UploadAsync(string bucket, string path, byte[] data, string? contentType = null);

    /// <summary>Uploads a local file to <paramref name="bucket"/> at <paramref name="path"/>, overwriting if present. Returns the public URL.</summary>
    Task<string> UploadFileAsync(string bucket, string path, string localFilePath, string? contentType = null);

    /// <summary>Downloads a file from <paramref name="bucket"/> at <paramref name="path"/> and returns its bytes.</summary>
    Task<byte[]> DownloadAsync(string bucket, string path);

    /// <summary>Downloads a file from <paramref name="bucket"/> at <paramref name="path"/> to a local file path.</summary>
    Task DownloadToFileAsync(string bucket, string path, string localFilePath);

    /// <summary>Returns the public URL for a file (bucket must be public).</summary>
    string GetPublicUrl(string bucket, string path);

    /// <summary>Creates a time-limited signed URL for a file in a private bucket.</summary>
    Task<string> GetSignedUrlAsync(string bucket, string path, int expiresInSeconds = 3600);
}
