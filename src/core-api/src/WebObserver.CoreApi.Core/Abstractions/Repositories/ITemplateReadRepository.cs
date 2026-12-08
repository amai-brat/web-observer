using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Core.Abstractions.Repositories;

/// <summary>
/// Репозиторий чтения шаблонов отслеживания.
/// </summary>
public interface ITemplateReadRepository
{
    /// <summary>
    /// Получить все шаблоны в порядке возрастания идентификатора.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Список всех шаблонов.</returns>
    Task<IReadOnlyList<Template>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить шаблон по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор шаблона.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Найденный шаблон или null.</returns>
    Task<Template?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
