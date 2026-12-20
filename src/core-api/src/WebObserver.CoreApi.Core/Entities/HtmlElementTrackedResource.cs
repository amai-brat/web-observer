namespace WebObserver.CoreApi.Core.Entities;

/// <summary>
/// Отслеживание элемента HTML-страницы.
/// </summary>
public class HtmlElementTrackedResource : TrackedResource
{
    /// <summary>
    /// URL страницы, на которой находится элемент.
    /// </summary>
    public required string PageUrl { get; set; }

    /// <summary>
    /// XPath-выражение, указывающее на элемент.
    /// </summary>
    public required string XPath { get; set; }
}
