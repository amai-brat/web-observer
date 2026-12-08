using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using WebObserver.CoreApi.Core.Abstractions;

namespace WebObserver.CoreApi.Infrastructure.S3;

/// <inheritdoc />
public class S3Storage : IS3Storage
{
    private readonly IAmazonS3 _client;
    private readonly string _bucket;

    public S3Storage(IOptions<S3Options> options)
    {
        var s3 = options.Value;
        _bucket = s3.Bucket;
        _client = new AmazonS3Client(
            s3.AccessKey,
            s3.SecretKey,
            new AmazonS3Config
            {
                ServiceURL = s3.ServiceUrl,
                ForcePathStyle = s3.ForcePathStyle,
            });
    }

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
            Expires = DateTime.UtcNow.Add(expiry)
        };

        return await _client.GetPreSignedURLAsync(request); 
    }
}
