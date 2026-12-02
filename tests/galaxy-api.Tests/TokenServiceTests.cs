using System.Text;
using galaxy_api.Entities;
using galaxy_api.Interfaces;
using galaxy_api.Options;
using galaxy_api.Services;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace galaxy_api.Tests;

// ตรวจ TokenService โดยไม่ต้องใช้ฐานข้อมูล
public class TokenServiceTests
{
    private readonly JwtOptions _jwt = new()
    {
        Issuer = "test-issuer", Audience = "test-audience", Key = new string('k', 40),
        AccessMinutes = 15, RefreshDays = 7, MaxFailedLogins = 5, LockMinutes = 15
    };

    private TokenService Create() => new(Microsoft.Extensions.Options.Options.Create(_jwt), TimeProvider.System);

    [Fact]
    public async Task AccessToken_IsSignedAndCarriesUserRolesAndPermissions()
    {
        var user = new User { Id = Guid.NewGuid(), Name = "Test", Email = "t@test.local", PasswordHash = "x" };
        var token = Create().CreateAccessToken(user,
            new TokenClaims(["admin"], ["role:read", "menu:read"], IsSuperAdmin: true));

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = _jwt.Issuer,
            ValidAudience = _jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key))
        });

        Assert.True(result.IsValid);
        var jwt = (JsonWebToken)result.SecurityToken;
        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal("t@test.local", jwt.GetClaim("email").Value);
        Assert.Equal(["admin"], jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value));
        Assert.Equal(["role:read", "menu:read"], jwt.Claims.Where(c => c.Type == "permission").Select(c => c.Value));
        Assert.Equal("true", jwt.GetClaim("super_admin").Value);
        Assert.True(jwt.ValidTo > DateTime.UtcNow.AddMinutes(14) && jwt.ValidTo < DateTime.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task AccessToken_WithAnotherKey_IsRejected()
    {
        var user = new User { Id = Guid.NewGuid(), Name = "Test", Email = "t@test.local", PasswordHash = "x" };
        var token = Create().CreateAccessToken(user, new TokenClaims([], [], false));

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = _jwt.Issuer,
            ValidAudience = _jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(new string('x', 40)))
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void RefreshToken_IsRandom_AndHashMatchesTheToken()
    {
        var service = Create();

        var (token1, hash1) = service.CreateRefreshToken();
        var (token2, _) = service.CreateRefreshToken();

        Assert.NotEqual(token1, token2);
        Assert.Equal(64, hash1.Length);
        Assert.Equal(hash1, service.HashRefreshToken(token1));
    }
}
