using Cronos;
using FluentValidation;

namespace WebObserver.CoreApi.Feature.TrackedResources.Create;

/// <summary>
/// Валидатор запроса создания отслеживаемого ресурса.
/// </summary>
public class CreateTrackedResourceRequestValidator : AbstractValidator<CreateTrackedResourceRequest>
{
    public CreateTrackedResourceRequestValidator()
    {
        RuleFor(x => x.TemplateId)
            .GreaterThan(0);

        RuleFor(x => x.CronExpression)
            .NotEmpty()
            .Must(expression =>
                CronExpression.TryParse(expression, CronFormat.Standard, out _) ||
                CronExpression.TryParse(expression, CronFormat.IncludeSeconds, out _))
            .WithMessage("Значение не является корректным cron-выражением.");

        RuleFor(x => ((CreateFileTrackedResourceRequest)x).FileUrl)
            .NotEmpty()
            .MaximumLength(2048)
            .When(x => x is CreateFileTrackedResourceRequest);

        RuleFor(x => ((CreateYoutubePlaylistTrackedResourceRequest)x).PlaylistUrl)
            .NotEmpty()
            .MaximumLength(2048)
            .When(x => x is CreateYoutubePlaylistTrackedResourceRequest);
    }
}
