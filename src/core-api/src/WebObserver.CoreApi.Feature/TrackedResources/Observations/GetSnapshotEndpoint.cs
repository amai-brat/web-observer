using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Feature.Abstractions;
using WebObserver.CoreApi.Core.Entities;

namespace WebObserver.CoreApi.Feature.TrackedResources.Observations;

/// <summary>
/// Ответ с метаданными и содержимым снимка.
/// </summary>
public record GetSnapshotResponse
{
    /// <summary>
    /// Идентификатор наблюдения.
    /// </summary>
    public required Guid ObservationId { get; init; }

    /// <summary>
    /// Дата и время наблюдения.
    /// </summary>
    public required DateTimeOffset OccuredAt { get; init; }

    /// <summary>
    /// Etag снимка.
    /// </summary>
    public string? Etag { get; init; }

    /// <summary>
    /// SHA-256 хеш содержимого.
    /// </summary>
    public required string Sha256Sum { get; init; }

    /// <summary>
    /// Размер содержимого в байтах.
    /// </summary>
    public required long Length { get; init; }

    /// <summary>
    /// Содержимое снимка в base64. Отсутствует, если размер превышает 64 КБ.
    /// </summary>
    public string? ContentBase64 { get; init; }
}

/// <summary>
/// Возвращает снимок наблюдения.
/// </summary>
public class GetSnapshotEndpoint : EndpointBase
{
    private const long InlineContentLimitBytes = 64 * 1024;

    /// <inheritdoc />
    public override string Name => "GetSnapshot";

    /// <inheritdoc />
    protected override RouteHandlerBuilder MapEndpointCore(IEndpointRouteBuilder app)
    {
        return app.MapGet("tracked-resources/{id:guid}/observations/{observationId:guid}/snapshot", HandleAsync)
            .Produces<GetSnapshotResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithSummary("Снимок наблюдения.")
            .WithDescription("Возвращает снимок наблюдения: JSON с метаданными и содержимым в base64, если размер не превышает 64 КБ, иначе файл с содержимым.");
    }

    private static async Task<IResult> HandleAsync(
        [FromRoute] Guid id,
        [FromRoute] Guid observationId,
        [FromServices] IReadDbContext dbContext,
        [FromServices] IS3Storage storage,
        [FromServices] ICurrentUser currentUser,
        CancellationToken cancellationToken)
    {
        bool resourceExists = await dbContext.TrackedResources
            .AsNoTracking()
            .AnyAsync(r => r.Id == id && r.UserId == currentUser.Id && !r.IsDeleted, cancellationToken);
        if (!resourceExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Ресурс не найден.",
                detail: $"Отслеживаемый ресурс с идентификатором {id} не найден.");
        }

        // Снапшот ищется только среди наблюдений проверенного ресурса,
        // иначе по чужому observationId можно получить чужие данные.
        var snapshot = await dbContext.FileSnapshots
            .AsNoTracking()
            .Where(s => s.ObservationId == observationId && s.Observation!.TrackedResourceId == id)
            .Select(s => new
            {
                s.ObservationId,
                s.Observation!.OccuredAt,
                s.Etag,
                s.Sha256Sum,
                s.Length,
                s.ObjectKey,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (snapshot is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Снимок не найден.",
                detail: $"Снимок для наблюдения с идентификатором {observationId} не найден.");
        }

        if (snapshot.Length > InlineContentLimitBytes)
        {
            Stream content = await storage.GetAsync(snapshot.ObjectKey, cancellationToken);
            return TypedResults.File(content, "application/octet-stream", $"snapshot-{observationId}");
        }

        await using Stream stream = await storage.GetAsync(snapshot.ObjectKey, cancellationToken);
        using MemoryStream buffer = new();
        await stream.CopyToAsync(buffer, cancellationToken);

        return TypedResults.Ok(new GetSnapshotResponse
        {
            ObservationId = observationId,
            OccuredAt = snapshot.OccuredAt,
            Etag = snapshot.Etag,
            Sha256Sum = snapshot.Sha256Sum,
            Length = snapshot.Length,
            ContentBase64 = Convert.ToBase64String(buffer.ToArray()),
        });
    }
}
