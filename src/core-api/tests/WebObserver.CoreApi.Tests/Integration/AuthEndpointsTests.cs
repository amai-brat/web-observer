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
[Collection(CoreApiFactory.CollectionName)]
public class AuthEndpointsTests
{
    private readonly CoreApiFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointsTests(CoreApiFactory factory)
    {
        _factory = factory;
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

        var response = await _client.PostAsJsonAsync("api/v1/auth/signup", request);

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
        var response = await _client.PostAsJsonAsync("api/v1/auth/signup", request);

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

        var response = await _client.PostAsJsonAsync("api/v1/auth/signup", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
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
        var response = await _client.PostAsJsonAsync("api/v1/auth/signin", signIn);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadFromJsonAsync<SignInResponse>();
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
        var response = await _client.PostAsJsonAsync("api/v1/auth/signin", signIn);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Templates_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("api/v1/templates");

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
        var signInResponse = await _client.PostAsJsonAsync(
            "api/v1/auth/signin",
            new SignInRequest { Email = signUp.Email, Password = signUp.Password });
        var signIn = await signInResponse.Content.ReadFromJsonAsync<SignInResponse>();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", signIn!.AccessToken);
        var response = await _client.GetAsync("api/v1/templates");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadFromJsonAsync<GetTemplatesResponse>();
        Assert.NotNull(content);
        Assert.Equal(3, content!.Templates.Count);

        var template = content.Templates[0];
        Assert.Equal(1, template.Id);
        Assert.Equal("Файл в интернете", template.Name);
        Assert.Equal("file", template.Discriminator);
        Assert.True(template.SupportsStorage);
        Assert.Equal("file_sha256_changed", template.Trigger);
        Assert.Equal("Изменился SHA-256 файла", template.TriggerDescription);

        var playlistTemplate = content.Templates[1];
        Assert.Equal(2, playlistTemplate.Id);
        Assert.Equal("Плейлист YouTube", playlistTemplate.Name);
        Assert.Equal("youtube_playlist", playlistTemplate.Discriminator);
        Assert.False(playlistTemplate.SupportsStorage);
        Assert.Equal("youtube_video_unavailable", playlistTemplate.Trigger);
        Assert.Equal("Ролик плейлиста стал недоступен", playlistTemplate.TriggerDescription);

        var htmlElementTemplate = content.Templates[2];
        Assert.Equal(3, htmlElementTemplate.Id);
        Assert.Equal("Элемент HTML", htmlElementTemplate.Name);
        Assert.Equal("html_element", htmlElementTemplate.Discriminator);
        Assert.False(htmlElementTemplate.SupportsStorage);
        Assert.Equal("html_element_value_changed", htmlElementTemplate.Trigger);
        Assert.Equal("Изменилось значение элемента HTML", htmlElementTemplate.TriggerDescription);
    }
}
