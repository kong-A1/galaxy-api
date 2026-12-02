using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using galaxy_api.Entities;
using galaxy_api.Interfaces;
using galaxy_api.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace galaxy_api.Services;

public class TokenService(IOptions<JwtOptions> options, TimeProvider time) : ITokenService
{
    private readonly JwtOptions _jwt = options.Value;

    public string CreateAccessToken(User user, TokenClaims claims)
    {
        // ชื่อ claim ตั้งเอง: sub, email, name, jti, role, permission, super_admin
        var identity = new ClaimsIdentity();
        identity.AddClaim(new Claim("sub", user.Id.ToString()));
        identity.AddClaim(new Claim("email", user.Email));
        identity.AddClaim(new Claim("name", user.Name));
        identity.AddClaim(new Claim("jti", Guid.NewGuid().ToString()));

        foreach (var role in claims.Roles) identity.AddClaim(new Claim("role", role));
        foreach (var permission in claims.Permissions) identity.AddClaim(new Claim("permission", permission));
        if (claims.IsSuperAdmin) identity.AddClaim(new Claim("super_admin", "true"));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = identity,
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Expires = time.GetUtcNow().AddMinutes(_jwt.AccessMinutes).UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    // สุ่ม 32 byte (256 บิต) ทำให้เดาไม่ได้ ส่งค่าจริงให้ client และเก็บเฉพาะ hash ในฐาน
    public (string Token, string Hash) CreateRefreshToken()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (token, HashRefreshToken(token));
    }

    // SHA-256 เป็น hex พิมพ์เล็ก 64 ตัว (คอลัมน์ token_hash กว้าง 64)
    public string HashRefreshToken(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
