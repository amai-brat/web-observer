using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WebObserver.CoreApi.Core.Abstractions;
using WebObserver.CoreApi.Infrastructure.Data;

using Xunit;

namespace WebObserver.CoreApi.Tests.Integration;

/// <summary>
/// Фабрика тестового приложения: подменяет PostgreSQL на SQLite в памяти.
/// </summary>
public class CoreApiFactory : WebApplicationFactory<Program>
{
    // Одно соединение для обоих контекстов: в тестах нет репликации Write -> Read,
    // поэтому ReadDbContext должен видеть данные, записанные через WriteDbContext.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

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
            services.RemoveAll<IWriteDbContext>();
            services.RemoveAll<IReadDbContext>();
            services.RemoveAll<Npgsql.NpgsqlDataSource>();

            services.AddDbContext<WriteDbContext>(options => options
                .UseSqlite(_connection));

            services.AddDbContext<ReadDbContext>(options => options
                .UseSqlite(_connection));

            services.AddScoped<IWriteDbContext>(sp => sp.GetRequiredService<WriteDbContext>());
            services.AddScoped<IReadDbContext>(sp => sp.GetRequiredService<ReadDbContext>());
        });
    }

    /// <summary>
    /// Создаёт схему БД и сидирует шаблоны.
    /// </summary>
    public void InitializeDatabase()
    {
        _connection.Open();

        using IServiceScope scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<WriteDbContext>().Database.EnsureCreated();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
