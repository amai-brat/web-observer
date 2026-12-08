using WebObserver.CoreApi.Infrastructure.Auth;

using Xunit;

namespace WebObserver.CoreApi.Tests.Auth;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ReturnsThreeParts()
    {
        var hash = _hasher.Hash("password123");

        var parts = hash.Split('.');
        Assert.Equal(3, parts.Length);
    }

    [Fact]
    public void Hash_UsesExpectedIterations()
    {
        var hash = _hasher.Hash("password123");

        var iterations = hash.Split('.')[0];
        Assert.Equal("100000", iterations);
    }

    [Fact]
    public void Hash_ProducesDifferentHashesForSamePassword()
    {
        var first = _hasher.Hash("password123");
        var second = _hasher.Hash("password123");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Verify_WithCorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("password123");

        Assert.True(_hasher.Verify("password123", hash));
    }

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("password123");

        Assert.False(_hasher.Verify("wrong-password", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("1.2.3.4")]
    [InlineData("abc.def.ghi")]
    [InlineData("100000.!!!not-base64!!!.YWJj")]
    public void Verify_WithMalformedHash_ReturnsFalse(string malformedHash)
    {
        Assert.False(_hasher.Verify("password123", malformedHash));
    }
}
