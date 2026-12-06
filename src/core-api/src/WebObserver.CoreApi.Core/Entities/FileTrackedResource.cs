namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Отслеживание файла в интернете.
/// </summary>
public class FileTrackedResource : TrackedResource
{
    public required string FileUrl { get; set; }
}
