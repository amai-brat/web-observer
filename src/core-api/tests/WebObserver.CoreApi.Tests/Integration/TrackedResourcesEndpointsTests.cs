using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WebObserver.CoreApi.Feature.Auth.SignIn;
using WebObserver.CoreApi.Feature.Auth.SignUp;
using WebObserver.CoreApi.Feature.TrackedResources.Create;
using WebObserver.CoreApi.Feature.TrackedResources.Get;
using WebObserver.CoreApi.Feature.TrackedResources.Update;
using Xunit;

namespace WebObserver.CoreApi.Tests.Integration;

/// <summary>
/// Интеграционные тесты ручек отслеживаемых ресурсов.
/// </summary>
[Collection(CoreApiFactory.CollectionName)]
public class TrackedResourcesEndpointsTests
{
    private readonly CoreApiFactory _factory;
    private readonly HttpClient _client;

    public TrackedResourcesEndpointsTests(CoreApiFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    /// <summary>
    /// Зарегистрировать пользователя и вернуть клиент с Bearer-токеном.
    /// </summary>
    private async Task<HttpClient> CreateAuthorizedClientAsync(string email)
    {
        var signUp = new SignUpRequest
        {
            Name = "Тестовый пользователь",
            Email = email,
            Password = "password123",
        };
        await _client.PostAsJsonAsync("api/v1/auth/signup", signUp);
        var signInResponse = await _client.PostAsJsonAsync(
            "api/v1/auth/signin",
            new SignInRequest { Email = email, Password = signUp.Password });
        var signIn = await signInResponse.Content.ReadFromJsonAsync<SignInResponse>();

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", signIn!.AccessToken);
        return client;
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithId()
    {
        var client = await CreateAuthorizedClientAsync("create@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };

        var response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var content = await response.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();
        Assert.NotNull(content);
        Assert.NotEqual(Guid.Empty, content!.Id);
    }

    [Fact]
    public async Task CreateYoutubePlaylist_ReturnsCreatedAndCanBeRead()
    {
        var client = await CreateAuthorizedClientAsync("create-playlist@example.com");
        CreateTrackedResourceRequest request = new CreateYoutubePlaylistTrackedResourceRequest
        {
            TemplateId = 2,
            CronExpression = "0 12 * * *",
            PlaylistUrl = "https://www.youtube.com/playlist?list=PL1234567890",
        };

        var response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();
        Assert.NotNull(created);

        var getResponse = await client.GetAsync($"api/v1/tracked-resources/{created!.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var resource = await getResponse.Content.ReadFromJsonAsync<YoutubePlaylistGetTrackedResourceResponse>();
        Assert.NotNull(resource);
        Assert.Equal(2, resource!.TemplateId);
        Assert.Equal("https://www.youtube.com/playlist?list=PL1234567890", resource.PlaylistUrl);
        Assert.Null(resource.PlaylistName);
        Assert.Empty(resource.UnavailableVideos);
    }

    [Fact]
    public async Task CreateYoutubePlaylist_WithFileTemplate_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync("create-playlist-wrong-template@example.com");
        CreateTrackedResourceRequest request = new CreateYoutubePlaylistTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            PlaylistUrl = "https://www.youtube.com/playlist?list=PL1234567890",
        };

        var response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateHtmlElement_ReturnsCreatedAndCanBeRead()
    {
        var client = await CreateAuthorizedClientAsync("create-html-element@example.com");
        CreateTrackedResourceRequest request = new CreateHtmlElementTrackedResourceRequest
        {
            TemplateId = 3,
            CronExpression = "0 0 1 * *",
            PageUrl = "https://example.com/",
            XPath = "//h1",
        };

        var response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();
        Assert.NotNull(created);

        var resource = await client.GetFromJsonAsync<HtmlElementGetTrackedResourceResponse>(
            $"api/v1/tracked-resources/{created!.Id}");
        Assert.NotNull(resource);
        Assert.Equal(3, resource!.TemplateId);
        Assert.Equal("https://example.com/", resource.PageUrl);
        Assert.Equal("//h1", resource.XPath);
        // Первое наблюдение не ждёт срока по расписанию.
        Assert.True(resource.NextRunAt <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task CreateHtmlElement_WithFileTemplate_ReturnsBadRequest()
    {
        var client = await CreateAuthorizedClientAsync("create-html-element-wrong-template@example.com");
        CreateTrackedResourceRequest request = new CreateHtmlElementTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            PageUrl = "https://example.com/",
            XPath = "//h1",
        };

        var response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_TemplateNotFound_ReturnsNotFound()
    {
        var client = await CreateAuthorizedClientAsync("create-missing-template@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 999,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };

        var response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidCron_ReturnsValidationProblem()
    {
        var client = await CreateAuthorizedClientAsync("create-invalid-cron@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "not-a-cron",
            FileUrl = "https://example.com/file.txt",
        };

        var response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.Count > 0);
    }

    [Fact]
    public async Task Get_AfterCreate_ReturnsResource()
    {
        var client = await CreateAuthorizedClientAsync("get@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        var createResponse = await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        var response = await client.GetAsync($"api/v1/tracked-resources/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var resource = await response.Content.ReadFromJsonAsync<FileGetTrackedResourceResponse>();
        Assert.NotNull(resource);
        Assert.Equal(created.Id, resource!.Id);
        Assert.Equal(1, resource.TemplateId);
        Assert.Equal("0 12 * * *", resource.CronExpression);
        Assert.Equal("https://example.com/file.txt", resource.FileUrl);
        Assert.NotNull(resource.NextRunAt);
    }

    [Fact]
    public async Task Get_ForeignResource_ReturnsNotFound()
    {
        var ownerClient = await CreateAuthorizedClientAsync("owner@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        var createResponse = await ownerClient.PostAsJsonAsync("api/v1/tracked-resources", request);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        var otherClient = await CreateAuthorizedClientAsync("other@example.com");
        var response = await otherClient.GetAsync($"api/v1/tracked-resources/{created!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsPagedItems()
    {
        var client = await CreateAuthorizedClientAsync("list@example.com");
        for (var i = 0; i < 3; i++)
        {
            CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
            {
                TemplateId = 1,
                CronExpression = "0 12 * * *",
                FileUrl = $"https://example.com/file-{i}.txt",
            };
            await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        }

        var response = await client.GetAsync("api/v1/tracked-resources?page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, content.GetProperty("items").GetArrayLength());
        Assert.Equal(1, content.GetProperty("page").GetInt32());
        Assert.Equal(2, content.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, content.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Update_ReturnsNoContentAndChangesCron()
    {
        var client = await CreateAuthorizedClientAsync("update@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        var createResponse = await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        var update = new UpdateTrackedResourceRequest { CronExpression = "30 6 * * 1" };
        var updateResponse = await client.PatchAsJsonAsync($"api/v1/tracked-resources/{created!.Id}", update);

        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        var getResponse = await client.GetAsync($"api/v1/tracked-resources/{created.Id}");
        var resource = await getResponse.Content.ReadFromJsonAsync<FileGetTrackedResourceResponse>();
        Assert.Equal("30 6 * * 1", resource!.CronExpression);
    }

    [Fact]
    public async Task Delete_ReturnsNoContentAndHidesResource()
    {
        var client = await CreateAuthorizedClientAsync("delete@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        var createResponse = await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        var deleteResponse = await client.DeleteAsync($"api/v1/tracked-resources/{created!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        var getResponse = await client.GetAsync($"api/v1/tracked-resources/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
}
