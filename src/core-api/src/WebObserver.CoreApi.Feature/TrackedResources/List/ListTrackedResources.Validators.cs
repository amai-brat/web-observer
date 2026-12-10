using FluentValidation;

namespace WebObserver.CoreApi.Feature.TrackedResources.List;

/// <summary>
/// Валидатор параметров пагинации.
/// </summary>
public class ListTrackedResourcesRequestValidator : AbstractValidator<ListTrackedResourcesRequest>
{
    public ListTrackedResourcesRequestValidator()
    {
        RuleFor(x => x.Page)
            .InclusiveBetween(1, int.MaxValue);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100);
    }
}
