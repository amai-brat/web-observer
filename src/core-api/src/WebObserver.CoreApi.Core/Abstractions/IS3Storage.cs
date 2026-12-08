namespace WebObserver.CoreApi.Core.Abstractions;

/// <summary>
/// S3-хранилище снапшотов.
/// </summary>
public interface IS3Storage
{
    /// <summary>
    /// Скачать объект из хранилища.
    /// </summary>
    /// <param name="objectKey">Ключ объекта в хранилище.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Поток с содержимым объекта.</returns>
    public Task<Stream> GetAsync(string objectKey, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить временную ссылку на объект.
    /// </summary>
    /// <param name="objectKey">Ключ объекта в хранилище.</param>
    /// <param name="expiry">Время действия ссылки.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Ссылка на объект.</returns>
    Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken cancellationToken = default);
}
