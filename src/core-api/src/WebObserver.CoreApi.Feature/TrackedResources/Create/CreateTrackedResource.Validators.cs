using System.Xml.XPath;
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

        RuleFor(x => ((CreateHtmlElementTrackedResourceRequest)x).PageUrl)
            .NotEmpty()
            .MaximumLength(2048)
            .Must(IsHttpUrl)
            .WithMessage("Значение не является корректным http(s)-адресом.")
            .When(x => x is CreateHtmlElementTrackedResourceRequest);

        RuleFor(x => ((CreateHtmlElementTrackedResourceRequest)x).XPath)
            .NotEmpty()
            .MaximumLength(2048)
            .Must(IsNodeSetXPath)
            .WithMessage("Значение не является XPath-выражением, выбирающим элемент.")
            .When(x => x is CreateHtmlElementTrackedResourceRequest);
    }

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static bool IsNodeSetXPath(string value)
    {
        try
        {
            return XPathExpression.Compile(value).ReturnType == XPathResultType.NodeSet;
        }
        catch (Exception ex) when (ex is XPathException or ArgumentException)
        {
            return false;
        }
    }
}
