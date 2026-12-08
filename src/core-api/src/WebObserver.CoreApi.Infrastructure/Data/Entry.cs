using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using WebObserver.CoreApi.Core.Abstractions.Repositories;
using WebObserver.CoreApi.Infrastructure.Data.Repositories;

namespace WebObserver.CoreApi.Infrastructure.Data;

public static class Entry
{
    /// <summary>
    /// Зарегистрировать контексты чтения и записи на PostgreSQL.
    /// </summary>
    public static IServiceCollection AddData(this IServiceCollection services, IConfiguration configuration)
    {
        var writeConnectionString = configuration.GetConnectionString("WriteDb")
            ?? throw new InvalidOperationException("Connection string 'WriteDb' is not configured.");

        var readConnectionString = configuration.GetConnectionString("ReadDb")
            ?? throw new InvalidOperationException("Connection string 'ReadDb' is not configured.");

        var writeDataSource = new NpgsqlDataSourceBuilder(writeConnectionString)
            .ConfigureJsonOptions(JsonbSerializerOptions.Create())
            .EnableDynamicJson()
            .Build();

        var readDataSource = new NpgsqlDataSourceBuilder(readConnectionString)
            .ConfigureJsonOptions(JsonbSerializerOptions.Create())
            .EnableDynamicJson()
            .Build();

        services.AddSingleton(writeDataSource);
        services.AddSingleton(readDataSource);

        services.AddDbContext<WriteDbContext>(options => options
            .UseNpgsql(writeDataSource)
            .UseSnakeCaseNamingConvention());

        services.AddDbContext<ReadDbContext>(options => options
            .UseNpgsql(readDataSource)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUserReadRepository, UserReadRepository>();
        services.AddScoped<IUserWriteRepository, UserWriteRepository>();
        services.AddScoped<ITemplateReadRepository, TemplateReadRepository>();
        services.AddScoped<ITrackedResourceReadRepository, TrackedResourceReadRepository>();
        services.AddScoped<ITrackedResourceWriteRepository, TrackedResourceWriteRepository>();
        services.AddScoped<IObservationReadRepository, ObservationReadRepository>();
        services.AddScoped<IDiffReadRepository, DiffReadRepository>();
        services.AddScoped<ISnapshotReadRepository, SnapshotReadRepository>();

        return services;
    }
}
