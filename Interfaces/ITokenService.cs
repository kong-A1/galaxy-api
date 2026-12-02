using galaxy_api.Entities;

namespace galaxy_api.Interfaces;

public interface ITokenService
{
    // access token (JWT) ของ user พร้อม role และ permission ใน token
    string CreateAccessToken(User user, TokenClaims claims);

    // refresh token ใหม่: ค่าจริงส่งให้ client ส่วนที่เก็บในฐานเป็น hash
    (string Token, string Hash) CreateRefreshToken();

    // hash ของ refresh token ที่ client ส่งมา (เพื่อไปค้นในฐาน)
    string HashRefreshToken(string token);
}

// ข้อมูลสิทธิ์ที่ใส่ใน access token
public record TokenClaims(IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions, bool IsSuperAdmin);