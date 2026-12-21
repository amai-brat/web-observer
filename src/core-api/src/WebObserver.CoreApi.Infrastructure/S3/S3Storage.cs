using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using WebObserver.CoreApi.Core.Abstractions;

namespace WebObserver.CoreApi.Infrastructure.S3;

/// <inheritdoc />
public class S3Storage : IS3Storage
{
    private readonly IAmazonS3 _client;
    private readonly IAmazonS3 _presignClient;
    private readonly Protocol _presignProtocol;
    private readonly string _bucket;

    public S3Storage(IOptions<S3Options> options)
    {
        var s3 = options.Value;
        var publicServiceUrl = string.IsNullOrWhiteSpace(s3.PublicServiceUrl)
            ? s3.ServiceUrl
            : s3.PublicServiceUrl;

        _bucket = s3.Bucket;
        _client = CreateClient(s3, s3.ServiceUrl);
        _presignClient = publicServiceUrl == s3.ServiceUrl
            ? _client
            : CreateClient(s3, publicServiceUrl);
        _presignProtocol = new Uri(publicServiceUrl).Scheme == Uri.UriSchemeHttps
            ? Protocol.HTTPS
            : Protocol.HTTP;
    }

    private static AmazonS3Client CreateClient(S3Options s3, string serviceUrl) =>
        new(
            s3.AccessKey,
            s3.SecretKey,
            new AmazonS3Config
            {
                ServiceURL = serviceUrl,
                ForcePathStyle = s3.ForcePathStyle,
            });

    /// <inheritdoc />
    public async Task<Stream> GetAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        var response = await _client.GetObjectAsync(
            new GetObjectRequest
            {
                BucketName = _bucket,
                Key = objectKey,
            },
            cancellationToken);

        return response.ResponseStream;
    }

    /// <inheritdoc />
    public async Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiry, CancellationToken cancellationToken = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Protocol = _presignProtocol,
            Expires = DateTime.UtcNow.Add(expiry)
        };

        return await _presignClient.GetPreSignedURLAsync(request);
    }
}
