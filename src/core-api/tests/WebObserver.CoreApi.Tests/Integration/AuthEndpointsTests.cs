using System.Net;
using Microsoft.AspNetCore.Mvc;
using WebObserver.CoreApi.Feature.Auth.SignIn;
using WebObserver.CoreApi.Feature.Auth.SignUp;
using WebObserver.CoreApi.Feature.Templates.GetTemplates;
using Xunit;

namespace WebObserver.CoreApi.Tests.Integration;

/// <summary>
/// Интеграционные тесты ручек регистрации и входа.
/// </summary>
public class AuthEndpointsTests : IClassFixture<CoreApiFactory>
{
    private readonly CoreApiFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointsTests(CoreApiFactory factory)
    {
        _factory = factory;
        _factory.InitializeDatabase();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task SignUp_ReturnsNoContent()
    {
        var request = new SignUpRequest
        {
            Name = "Иван",
            Email = "ivan@example.com",
            Password = "password123",
        };

        HttpResponseMessage response = await _client.PostAsJsonAsync("api/v1/auth/signup", request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task SignUp_DuplicateEmail_ReturnsConflict()
    {
        var request = new SignUpRequest
        {
            Name = "Пётр",
            Email = "duplicate@example.com",
            Password = "password123",
        };

        await _client.PostAsJsonAsync("api/v1/auth/signup", request);
        HttpResponseMessage response = await _client.PostAsJsonAsync("api/v1/auth/signup", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task SignUp_InvalidRequest_ReturnsValidationProblem()
    {
        var request = new SignUpRequest
        {
            Name = "",
            Email = "not-an-email",
            Password = "short",
        };

        HttpResponseMessage response = await _client.PostAsJsonAsync("api/v1/auth/signup", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.Count > 0);
    }

    [Fact]
    public async Task SignIn_AfterSignUp_ReturnsToken()
    {
        var signUp = new SignUpRequest
        {
            Name = "Анна",
            Email = "anna@example.com",
            Password = "password123",
        };
        await _client.PostAsJsonAsync("api/v1/auth/signup", signUp);

        var signIn = new SignInRequest { Email = signUp.Email, Password = signUp.Password };
        HttpResponseMessage response = await _client.PostAsJsonAsync("api/v1/auth/signin", signIn);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        SignInResponse? content = await response.Content.ReadFromJsonAsync<SignInResponse>();
        Assert.NotNull(content);
        Assert.False(string.IsNullOrWhiteSpace(content!.AccessToken));
    }

    [Fact]
    public async Task SignIn_WrongPassword_ReturnsUnauthorized()
    {
        var signUp = new SignUpRequest
        {
            Name = "Сергей",
            Email = "sergey@example.com",
            Password = "password123",
        };
        await _client.PostAsJsonAsync("api/v1/auth/signup", signUp);

        var signIn = new SignInRequest { Email = signUp.Email, Password = "wrong-password" };
        HttpResponseMessage response = await _client.PostAsJsonAsync("api/v1/auth/signin", signIn);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Templates_WithoutToken_ReturnsUnauthorized()
    {
        HttpResponseMessage response = await _client.GetAsync("api/v1/templates");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Templates_WithToken_ReturnsSeededTemplate()
    {
        var signUp = new SignUpRequest
        {
            Name = "Мария",
            Email = "maria@example.com",
            Password = "password123",
        };
        await _client.PostAsJsonAsync("api/v1/auth/signup", signUp);
        HttpResponseMessage signInResponse = await _client.PostAsJsonAsync(
            "api/v1/auth/signin",
            new SignInRequest { Email = signUp.Email, Password = signUp.Password });
        SignInResponse? signIn = await signInResponse.Content.ReadFromJsonAsync<SignInResponse>();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", signIn!.AccessToken);
        HttpResponseMessage response = await _client.GetAsync("api/v1/templates");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        GetTemplatesResponse? content = await response.Content.ReadFromJsonAsync<GetTemplatesResponse>();
        Assert.NotNull(content);
        TemplateResponse template = Assert.Single(content!.Templates);
        Assert.Equal(1, template.Id);
        Assert.Equal("Файл в интернете", template.Name);
        Assert.Equal("file", template.Discriminator);
        Assert.True(template.SupportsStorage);
    }
}
