using Microsoft.Extensions.Options;
using WebObserver.CoreApi.Infrastructure.S3;
using Xunit;

namespace WebObserver.CoreApi.Tests.S3;

public class S3StorageTests
{
    [Fact]
    public async Task GetPresignedUrlAsync_UsesPublicServiceUrl()
    {
        var storage = CreateStorage(publicServiceUrl: "http://public.example:9000");

        var url = await storage.GetPresignedUrlAsync("snapshots/file.txt", TimeSpan.FromMinutes(5));

        Assert.StartsWith("http://public.example:9000/web-observer/snapshots/file.txt?", url);
    }

    [Fact]
    public async Task GetPresignedUrlAsync_UsesHttpsSchemeForPublicHttpsUrl()
    {
        var storage = CreateStorage(publicServiceUrl: "https://s3.example.com");

        var url = await storage.GetPresignedUrlAsync("snapshots/file.txt", TimeSpan.FromMinutes(5));

        Assert.StartsWith("https://s3.example.com/web-observer/snapshots/file.txt?", url);
    }

    [Fact]
    public async Task GetPresignedUrlAsync_FallsBackToServiceUrl()
    {
        var storage = CreateStorage(publicServiceUrl: null);

        var url = await storage.GetPresignedUrlAsync("snapshots/file.txt", TimeSpan.FromMinutes(5));

        Assert.StartsWith("http://rustfs:9000/web-observer/snapshots/file.txt?", url);
    }

    private static S3Storage CreateStorage(string? publicServiceUrl) =>
        new(Options.Create(new S3Options
        {
            ServiceUrl = "http://rustfs:9000",
            PublicServiceUrl = publicServiceUrl,
            AccessKey = "access-key",
            SecretKey = "secret-key",
            Bucket = "web-observer",
            ForcePathStyle = true,
        }));
}
