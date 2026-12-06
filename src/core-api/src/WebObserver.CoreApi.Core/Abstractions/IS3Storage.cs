namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// S3-хранилище снапшотов.
/// </summary>
public interface IS3Storage
{
    /// <summary>
    /// Скачивает объект из хранилища.
    /// </summary>
    public Task<Stream> GetAsync(string objectKey, CancellationToken cancellationToken = default);
}
