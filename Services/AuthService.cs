using galaxy_api.Data;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Entities;
using galaxy_api.Interfaces;
using galaxy_api.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace galaxy_api.Services;

public class AuthService(
    AppDbContext db,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokens,
    IOptions<JwtOptions> options,
    TimeProvider time) : IAuthService
{
    private readonly JwtOptions _jwt = options.Value;

    // hash ปลอมไว้ตรวจเมื่อไม่พบผู้ใช้ เพื่อให้เวลาตอบใกล้เคียงกับกรณีรหัสผ่านผิด (ไม่บอกว่าอีเมลนี้มีในระบบ)
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(null!, "dummy-password");

    public async Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLower();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email.ToLower() == email, ct);

        // ไม่พบ หรือปิดใช้งาน (รวมผู้ใช้ระบบ): ตอบเหมือนรหัสผ่านผิด
        if (user is null || !user.IsActive)
        {
            passwordHasher.VerifyHashedPassword(null!, DummyHash, request.Password);
            return ErrorStatus.InvalidCredentials;
        }

        var now = time.GetUtcNow();

        // ถูกล็อกอยู่: ไม่ตรวจรหัสผ่านและไม่นับครั้งที่ผิดเพิ่ม
        if (user.LockedUntil > now)
        {
            return ErrorStatus.AccountLocked;
        }

        var verified = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verified == PasswordVerificationResult.Failed)
        {
            user.FailedLoginCount++;

            if (user.FailedLoginCount >= _jwt.MaxFailedLogins)
            {
                user.LockedUntil = now.AddMinutes(_jwt.LockMinutes);
                user.FailedLoginCount = 0;
            }

            await db.SaveChangesAsync(ct);
            return ErrorStatus.InvalidCredentials;
        }

        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        user.LastLoginAt = now;

        return await IssueTokensAsync(user, Guid.NewGuid(), client, ct);
    }

    // แลก refresh token เก่าเป็นชุดใหม่ (ใช้ได้ครั้งเดียว) ถ้ามีการใช้ token ที่ใช้ไปแล้วซ้ำ ถือว่าอาจถูกขโมย จึงยกเลิกทั้ง family
    public async Task<ServiceResult<AuthResponse>> RefreshAsync(RefreshRequest request, ClientInfo client, CancellationToken ct)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var token = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
        if (token is null) return ErrorStatus.SessionExpired;

        var now = time.GetUtcNow();

        if (token.RevokedAt is not null)
        {
            await RevokeFamilyAsync(token.FamilyId, ct);
            return ErrorStatus.SessionExpired;
        }

        if (token.ExpiresAt <= now) return ErrorStatus.SessionExpired;

        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == token.UserId, ct);
        if (user is null || !user.IsActive || user.LockedUntil > now)
        {
            await RevokeFamilyAsync(token.FamilyId, ct);
            return ErrorStatus.SessionExpired;
        }

        // ยกเลิก token เดิมแบบมีเงื่อนไข "ยังไม่ถูกยกเลิก" ในคำสั่งเดียว
        // ถ้ามี 2 คำขอพร้อมกัน มีเพียงคำขอเดียวที่ทำได้ อีกคำขอถือว่าใช้ซ้ำ
        var claimed = await db.RefreshTokens
            .Where(x => x.Id == token.Id && x.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now), ct);
        if (claimed == 0)
        {
            await RevokeFamilyAsync(token.FamilyId, ct);
            return ErrorStatus.SessionExpired;
        }

        return await IssueTokensAsync(user, token.FamilyId, client, ct);
    }

    // ออกจากระบบ: ยกเลิกทั้ง family ของ refresh token นี้ ไม่พบ token ก็ถือว่าสำเร็จ (เรียกซ้ำได้ และไม่บอกว่า token มีจริงหรือไม่)
    public async Task LogoutAsync(RefreshRequest request, CancellationToken ct)
    {
        var hash = tokens.HashRefreshToken(request.RefreshToken);
        var familyId = await db.RefreshTokens
            .Where(x => x.TokenHash == hash)
            .Select(x => (Guid?)x.FamilyId)
            .SingleOrDefaultAsync(ct);

        if (familyId is not null)
        {
            await RevokeFamilyAsync(familyId.Value, ct);
        }
    }

    private Task<int> RevokeFamilyAsync(Guid familyId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        return db.RefreshTokens
            .Where(x => x.FamilyId == familyId && x.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now), ct);
    }

    // ออก access token + refresh token ใหม่ (familyId เดียวกันคือ login ครั้งเดียวกัน) และบันทึกลงฐาน
    private async Task<AuthResponse> IssueTokensAsync(User user, Guid familyId, ClientInfo client, CancellationToken ct)
    {
        var claims = await LoadClaimsAsync(user.Id, ct);
        var (refreshToken, refreshHash) = tokens.CreateRefreshToken();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            FamilyId = familyId,
            ExpiresAt = time.GetUtcNow().AddDays(_jwt.RefreshDays),
            CreatedIp = Truncate(client.Ip, 45),
            UserAgent = Truncate(client.UserAgent, 255)
        });
        await db.SaveChangesAsync(ct);

        return new AuthResponse(
            tokens.CreateAccessToken(user, claims),
            refreshToken,
            _jwt.AccessMinutes * 60,
            new AuthUserResponse(user.Id, user.Name, user.Email, user.MustChangePassword));
    }

    // role ที่ใช้งานอยู่ของผู้ใช้ และสิทธิ์ที่ใช้งานอยู่ของ role เหล่านั้น
    private async Task<TokenClaims> LoadClaimsAsync(Guid userId, CancellationToken ct)
    {
        var roles = await (
                from ur in db.UserRoles
                join r in db.Roles on ur.RoleId equals r.Id
                where ur.UserId == userId && r.IsActive
                select new { r.Id, r.Code, r.IsSuperAdmin })
            .AsNoTracking()
            .ToListAsync(ct);

        var roleIds = roles.Select(r => r.Id).ToList();

        var permissions = await (
                from pr in db.PermissionRoles
                join p in db.Permissions on pr.PermissionId equals p.Id
                where roleIds.Contains(pr.RoleId) && p.IsActive
                select p.Code)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);

        return new TokenClaims(
            roles.Select(r => r.Code).Order().ToList(),
            permissions,
            roles.Any(r => r.IsSuperAdmin));
    }

    private static string? Truncate(string? value, int max) =>
        value is { Length: > 0 } ? value[..Math.Min(value.Length, max)] : null;
}
