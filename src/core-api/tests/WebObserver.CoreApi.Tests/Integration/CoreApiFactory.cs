using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using WebObserver.CoreApi.Infrastructure.Data;

namespace WebObserver.CoreApi.Tests.Integration;

/// <summary>
/// Фабрика тестового приложения: поднимает PostgreSQL в Testcontainers
/// и переподключает контексты записи/чтения к контейнеру.
/// </summary>
public sealed class CoreApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string CollectionName = "CoreApi";

    // Один контейнер на коллекцию: в тестах нет репликации Write -> Read,
    // поэтому ReadDbContext должен видеть данные, записанные через WriteDbContext.
    private readonly PostgreSqlContainer _postgreSqlContainer = new PostgreSqlBuilder("postgres:18").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<WriteDbContext>>();
            services.RemoveAll<DbContextOptions<ReadDbContext>>();
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<WriteDbContext>));
            services.RemoveAll(typeof(IDbContextOptionsConfiguration<ReadDbContext>));
            services.RemoveAll<WriteDbContext>();
            services.RemoveAll<ReadDbContext>();
            services.RemoveAll<Npgsql.NpgsqlDataSource>();

            var dataSource = new Npgsql.NpgsqlDataSourceBuilder(_postgreSqlContainer.GetConnectionString())
                .ConfigureJsonOptions(JsonbSerializerOptions.Create())
                .EnableDynamicJson()
                .Build();

            services.AddSingleton(dataSource);

            services.AddDbContext<WriteDbContext>(options => options
                .UseNpgsql(dataSource)
                .UseSnakeCaseNamingConvention());

            services.AddDbContext<ReadDbContext>(options => options
                .UseNpgsql(dataSource)
                .UseSnakeCaseNamingConvention());
        });
    }

    public async Task InitializeAsync()
    {
        await _postgreSqlContainer.StartAsync();

        // Миграции применяют схему и сидируют шаблоны.
        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<WriteDbContext>().Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgreSqlContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}

/// <summary>
/// Общая коллекция для всех интеграционных тестов: один контейнер PostgreSQL на запуск.
/// </summary>
[CollectionDefinition(CoreApiFactory.CollectionName)]
public sealed class CoreApiFactoryCollection : ICollectionFixture<CoreApiFactory>;
