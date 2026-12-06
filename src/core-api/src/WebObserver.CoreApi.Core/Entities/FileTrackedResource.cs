namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Отслеживание файла в интернете.
/// </summary>
public class FileTrackedResource : TrackedResource
{
    /// <summary>
    /// URL отслеживаемого файла.
    /// </summary>
    public required string FileUrl { get; set; }
}
