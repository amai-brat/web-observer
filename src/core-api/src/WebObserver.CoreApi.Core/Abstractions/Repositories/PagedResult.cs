namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Страница данных с общим количеством элементов.
/// </summary>
/// <typeparam name="T">Тип элемента страницы.</typeparam>
public sealed class PagedResult<T>
{
    /// <summary>
    /// Элементы страницы.
    /// </summary>
    public required IReadOnlyList<T> Items { get; init; }

    /// <summary>
    /// Общее количество элементов без учёта пагинации.
    /// </summary>
    public required int TotalCount { get; init; }
}
