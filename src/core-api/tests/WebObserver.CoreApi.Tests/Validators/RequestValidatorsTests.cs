using FluentValidation.TestHelper;
using WebObserver.CoreApi.Feature.Auth.SignIn;
using WebObserver.CoreApi.Feature.Auth.SignUp;
using WebObserver.CoreApi.Feature.TrackedResources.Create;
using WebObserver.CoreApi.Feature.TrackedResources.List;
using WebObserver.CoreApi.Feature.TrackedResources.Update;

using Xunit;

namespace WebObserver.CoreApi.Tests.Validators;

public class SignUpRequestValidatorTests
{
    private readonly SignUpRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_PassesValidation()
    {
        var request = new SignUpRequest { Name = "Иван", Email = "ivan@example.com", Password = "password123" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void EmptyName_FailsValidation()
    {
        var request = new SignUpRequest { Name = "", Email = "ivan@example.com", Password = "password123" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.Name);
    }

    [Fact]
    public void InvalidEmail_FailsValidation()
    {
        var request = new SignUpRequest { Name = "Иван", Email = "not-an-email", Password = "password123" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("")]
    public void ShortPassword_FailsValidation(string password)
    {
        var request = new SignUpRequest { Name = "Иван", Email = "ivan@example.com", Password = password };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.Password);
    }
}

public class SignInRequestValidatorTests
{
    private readonly SignInRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_PassesValidation()
    {
        var request = new SignInRequest { Email = "ivan@example.com", Password = "password123" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void InvalidEmail_FailsValidation()
    {
        var request = new SignInRequest { Email = "not-an-email", Password = "password123" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.Email);
    }

    [Fact]
    public void EmptyPassword_FailsValidation()
    {
        var request = new SignInRequest { Email = "ivan@example.com", Password = "" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.Password);
    }
}

public class CreateTrackedResourceRequestValidatorTests
{
    private readonly CreateTrackedResourceRequestValidator _validator = new();

    [Fact]
    public void ValidFileRequest_PassesValidation()
    {
        var request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 */5 * * *",
            FileUrl = "https://example.com/file.txt",
        };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void InvalidCronExpression_FailsValidation()
    {
        var request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "not-a-cron",
            FileUrl = "https://example.com/file.txt",
        };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.CronExpression);
    }

    [Fact]
    public void ZeroTemplateId_FailsValidation()
    {
        var request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 0,
            CronExpression = "0 */5 * * *",
            FileUrl = "https://example.com/file.txt",
        };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.TemplateId);
    }

    [Fact]
    public void EmptyFileUrl_FailsValidation()
    {
        var request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 */5 * * *",
            FileUrl = "",
        };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor("FileUrl");
    }

    [Theory]
    [InlineData("//h1")]
    [InlineData("/html/body/div[2]/table/tbody/tr[1]/td")]
    [InlineData("//*[@id=\"price\"]/span")]
    public void ValidHtmlElementRequest_PassesValidation(string xpath)
    {
        var outcome = _validator.TestValidate(CreateHtmlElementRequest("https://example.com/", xpath));
        outcome.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("//h1[")]
    [InlineData("count(//h1)")]
    public void InvalidXPath_FailsValidation(string? xpath)
    {
        var outcome = _validator.TestValidate(CreateHtmlElementRequest("https://example.com/", xpath!));
        outcome.ShouldHaveValidationErrorFor("XPath");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("example.com")]
    [InlineData("ftp://example.com/")]
    public void InvalidPageUrl_FailsValidation(string? pageUrl)
    {
        var outcome = _validator.TestValidate(CreateHtmlElementRequest(pageUrl!, "//h1"));
        outcome.ShouldHaveValidationErrorFor("PageUrl");
    }

    private static CreateHtmlElementTrackedResourceRequest CreateHtmlElementRequest(string pageUrl, string xpath) =>
        new()
        {
            TemplateId = 3,
            CronExpression = "0 */5 * * *",
            PageUrl = pageUrl,
            XPath = xpath,
        };
}

public class UpdateTrackedResourceRequestValidatorTests
{
    private readonly UpdateTrackedResourceRequestValidator _validator = new();

    [Fact]
    public void ValidCronExpression_PassesValidation()
    {
        var request = new UpdateTrackedResourceRequest { CronExpression = "0 0 * * *" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void InvalidCronExpression_FailsValidation()
    {
        var request = new UpdateTrackedResourceRequest { CronExpression = "invalid" };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.CronExpression);
    }
}

public class ListTrackedResourcesRequestValidatorTests
{
    private readonly ListTrackedResourcesRequestValidator _validator = new();

    [Fact]
    public void DefaultPaging_PassesValidation()
    {
        var request = new ListTrackedResourcesRequest();

        var outcome = _validator.TestValidate(request);
        outcome.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositivePage_FailsValidation(int page)
    {
        var request = new ListTrackedResourcesRequest { Page = page };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.Page);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void PageSizeOutOfRange_FailsValidation(int pageSize)
    {
        var request = new ListTrackedResourcesRequest { PageSize = pageSize };

        var outcome = _validator.TestValidate(request);
        outcome.ShouldHaveValidationErrorFor(x => x.PageSize);
    }
}
