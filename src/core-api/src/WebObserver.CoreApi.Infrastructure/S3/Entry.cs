using Microsoft.Extensions.DependencyInjection;

namespace WebObserver.CoreApi.Infrastructure.S3;

public static class Entry
{
    public static IServiceCollection AddS3(this IServiceCollection services)
    {
        return services;
    }
}
