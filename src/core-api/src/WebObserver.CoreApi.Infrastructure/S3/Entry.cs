using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WebObserver.CoreApi.Core.Abstractions;

namespace WebObserver.CoreApi.Infrastructure.S3;

public static class Entry
{
    public static IServiceCollection AddS3(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<S3Options>()
            .BindConfiguration(S3Options.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IS3Storage, S3Storage>();

        return services;
    }
}
