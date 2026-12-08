using FluentValidation;

namespace WebObserver.CoreApi.Feature.Observations.List;

/// <summary>
/// Валидатор параметров пагинации наблюдений.
/// </summary>
public class ListObservationsRequestValidator : AbstractValidator<ListObservationsRequest>
{
    public ListObservationsRequestValidator()
    {
        RuleFor(x => x.Page)
            .InclusiveBetween(1, int.MaxValue);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);
    }
}
