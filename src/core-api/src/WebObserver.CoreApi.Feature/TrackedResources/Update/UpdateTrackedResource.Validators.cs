using Cronos;
using FluentValidation;

namespace WebObserver.CoreApi.Feature.TrackedResources.Update;

/// <summary>
/// Валидатор запроса обновления расписания.
/// </summary>
public class UpdateTrackedResourceRequestValidator : AbstractValidator<UpdateTrackedResourceRequest>
{
    public UpdateTrackedResourceRequestValidator()
    {
        RuleFor(x => x.CronExpression)
            .NotEmpty()
            .Must(expression =>
                CronExpression.TryParse(expression, CronFormat.Standard, out _) ||
                CronExpression.TryParse(expression, CronFormat.IncludeSeconds, out _))
            .WithMessage("Значение не является корректным cron-выражением.");
    }
}
