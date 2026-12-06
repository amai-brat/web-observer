using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using WebObserver.CoreApi.Infrastructure.Auth;

using Xunit;

namespace WebObserver.CoreApi.Tests.Auth;

public class JwtTokenGeneratorTests
{
    private readonly JwtTokenGenerator _generator = new(
        Options.Create(new JwtOptions
        {
            Issuer = "test-issuer",
            Audience = "test-audience",
            SecretKey = "test-secret-key-with-length-at-least-32-characters",
            LifetimeMinutes = 30,
        }));

    [Fact]
    public void GenerateToken_ReturnsReadableJwt()
    {
        string token = _generator.GenerateToken(Guid.CreateVersion7(), "Иван", "ivan@example.com");

        var handler = new JwtSecurityTokenHandler();
        Assert.True(handler.CanReadToken(token));
    }

    [Fact]
    public void GenerateToken_ContainsExpectedClaims()
    {
        Guid userId = Guid.CreateVersion7();
        string token = _generator.GenerateToken(userId, "Иван", "ivan@example.com");

        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal(userId.ToString(), jwt.Subject);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Name && c.Value == "Иван");
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Email && c.Value == "ivan@example.com");
        Assert.Contains(jwt.Claims, c => c.Type == JwtRegisteredClaimNames.Jti);
    }

    [Fact]
    public void GenerateToken_UsesConfiguredIssuerAndAudience()
    {
        string token = _generator.GenerateToken(Guid.CreateVersion7(), "Иван", "ivan@example.com");

        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains("test-audience", jwt.Audiences);
    }

    [Fact]
    public void GenerateToken_ExpiresAfterConfiguredLifetime()
    {
        string token = _generator.GenerateToken(Guid.CreateVersion7(), "Иван", "ivan@example.com");

        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.True(jwt.ValidTo > DateTime.UtcNow.AddMinutes(29));
        Assert.True(jwt.ValidTo < DateTime.UtcNow.AddMinutes(31));
    }
}
