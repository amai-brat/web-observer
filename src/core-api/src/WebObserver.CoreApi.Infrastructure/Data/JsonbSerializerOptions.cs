using System.Text.Json;

namespace WebObserver.CoreApi.Infrastructure.Data;

/// <summary>
/// Настройки JSON-сериализации для jsonb-полей БД.
/// </summary>
public static class JsonbSerializerOptions
{
    /// <summary>
    /// Создать опции сериализации для jsonb.
    /// </summary>
    public static JsonSerializerOptions Create() => new()
    {
        PropertyNameCaseInsensitive = true,
    };
}
