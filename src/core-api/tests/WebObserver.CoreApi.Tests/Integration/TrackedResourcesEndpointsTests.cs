using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WebObserver.CoreApi.Feature.Auth.SignIn;
using WebObserver.CoreApi.Feature.Auth.SignUp;
using WebObserver.CoreApi.Feature.TrackedResources;
using WebObserver.CoreApi.Feature.TrackedResources.Create;
using WebObserver.CoreApi.Feature.TrackedResources.Get;
using WebObserver.CoreApi.Feature.TrackedResources.Update;
using Xunit;

namespace WebObserver.CoreApi.Tests.Integration;

/// <summary>
/// Интеграционные тесты ручек отслеживаемых ресурсов.
/// </summary>
public class TrackedResourcesEndpointsTests : IClassFixture<CoreApiFactory>
{
    private readonly CoreApiFactory _factory;
    private readonly HttpClient _client;

    public TrackedResourcesEndpointsTests(CoreApiFactory factory)
    {
        _factory = factory;
        _factory.InitializeDatabase();
        _client = _factory.CreateClient();
    }

    /// <summary>
    /// Регистрирует пользователя и возвращает клиент с Bearer-токеном.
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
        HttpResponseMessage signInResponse = await _client.PostAsJsonAsync(
            "api/v1/auth/signin",
            new SignInRequest { Email = email, Password = signUp.Password });
        SignInResponse? signIn = await signInResponse.Content.ReadFromJsonAsync<SignInResponse>();

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", signIn!.AccessToken);
        return client;
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithId()
    {
        HttpClient client = await CreateAuthorizedClientAsync("create@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };

        HttpResponseMessage response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        CreateTrackedResourceResponse? content = await response.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();
        Assert.NotNull(content);
        Assert.NotEqual(Guid.Empty, content!.Id);
    }

    [Fact]
    public async Task Create_TemplateNotFound_ReturnsNotFound()
    {
        HttpClient client = await CreateAuthorizedClientAsync("create-missing-template@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 999,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };

        HttpResponseMessage response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_InvalidCron_ReturnsValidationProblem()
    {
        HttpClient client = await CreateAuthorizedClientAsync("create-invalid-cron@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "not-a-cron",
            FileUrl = "https://example.com/file.txt",
        };

        HttpResponseMessage response = await client.PostAsJsonAsync("api/v1/tracked-resources", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.True(problem!.Errors.Count > 0);
    }

    [Fact]
    public async Task Get_AfterCreate_ReturnsResource()
    {
        HttpClient client = await CreateAuthorizedClientAsync("get@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        HttpResponseMessage createResponse = await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        CreateTrackedResourceResponse? created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        HttpResponseMessage response = await client.GetAsync($"api/v1/tracked-resources/{created!.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FileTrackedResourceResponse? resource = await response.Content.ReadFromJsonAsync<FileTrackedResourceResponse>();
        Assert.NotNull(resource);
        Assert.Equal(created.Id, resource!.Id);
        Assert.Equal(1, resource.TemplateId);
        Assert.Equal("0 12 * * *", resource.CronExpression);
        Assert.Equal("https://example.com/file.txt", resource.FileUrl);
    }

    [Fact]
    public async Task Get_ForeignResource_ReturnsNotFound()
    {
        HttpClient ownerClient = await CreateAuthorizedClientAsync("owner@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        HttpResponseMessage createResponse = await ownerClient.PostAsJsonAsync("api/v1/tracked-resources", request);
        CreateTrackedResourceResponse? created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        HttpClient otherClient = await CreateAuthorizedClientAsync("other@example.com");
        HttpResponseMessage response = await otherClient.GetAsync($"api/v1/tracked-resources/{created!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task List_ReturnsPagedItems()
    {
        HttpClient client = await CreateAuthorizedClientAsync("list@example.com");
        for (int i = 0; i < 3; i++)
        {
            CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
            {
                TemplateId = 1,
                CronExpression = "0 12 * * *",
                FileUrl = $"https://example.com/file-{i}.txt",
            };
            await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        }

        HttpResponseMessage response = await client.GetAsync("api/v1/tracked-resources?page=1&pageSize=2");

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
        HttpClient client = await CreateAuthorizedClientAsync("update@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        HttpResponseMessage createResponse = await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        CreateTrackedResourceResponse? created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        var update = new UpdateTrackedResourceRequest { CronExpression = "30 6 * * 1" };
        HttpResponseMessage updateResponse = await client.PatchAsJsonAsync($"api/v1/tracked-resources/{created!.Id}", update);

        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        HttpResponseMessage getResponse = await client.GetAsync($"api/v1/tracked-resources/{created.Id}");
        FileTrackedResourceResponse? resource = await getResponse.Content.ReadFromJsonAsync<FileTrackedResourceResponse>();
        Assert.Equal("30 6 * * 1", resource!.CronExpression);
    }

    [Fact]
    public async Task Delete_ReturnsNoContentAndHidesResource()
    {
        HttpClient client = await CreateAuthorizedClientAsync("delete@example.com");
        CreateTrackedResourceRequest request = new CreateFileTrackedResourceRequest
        {
            TemplateId = 1,
            CronExpression = "0 12 * * *",
            FileUrl = "https://example.com/file.txt",
        };
        HttpResponseMessage createResponse = await client.PostAsJsonAsync("api/v1/tracked-resources", request);
        CreateTrackedResourceResponse? created = await createResponse.Content.ReadFromJsonAsync<CreateTrackedResourceResponse>();

        HttpResponseMessage deleteResponse = await client.DeleteAsync($"api/v1/tracked-resources/{created!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        HttpResponseMessage getResponse = await client.GetAsync($"api/v1/tracked-resources/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
}
