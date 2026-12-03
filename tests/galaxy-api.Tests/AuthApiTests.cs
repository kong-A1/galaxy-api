using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace galaxy_api.Tests;

// ยิง /auth ผ่าน HTTP กับฐาน galaxy_test
public class AuthApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Password = "Passw0rd!";

    [Fact]
    public async Task Login_Success_ReturnsTokens_AndStoresOnlyTheRefreshHash()
    {
        var user = await AddUserAsync("Admin@Test.local");
        var role = await AddRoleAsync("admin", isSuperAdmin: true);
        var permission = await WithDbAsync(async db =>
        {
            var p = new Permission { Code = "role:read", NameTh = "ดูบทบาท", Module = "role" };
            db.Permissions.Add(p);
            await db.SaveChangesAsync();
            db.PermissionRoles.Add(new PermissionRole { RoleId = role.Id, PermissionId = p.Id });
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
            await db.SaveChangesAsync();
            return p;
        });

        Client.DefaultRequestHeaders.UserAgent.ParseAdd("galaxy-test/1.0");

        // อีเมลไม่สนตัวพิมพ์เล็กใหญ่
        var response = await LoginAsync("admin@test.LOCAL");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await ReadJsonAsync(response)).GetProperty("data");
        Assert.Equal(900, data.GetProperty("expiresIn").GetInt32());
        Assert.Equal(user.Id, data.GetProperty("user").GetProperty("id").GetGuid());

        var jwt = new JsonWebToken(data.GetProperty("accessToken").GetString());
        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal(["admin"], jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value));
        Assert.Equal([permission.Code], jwt.Claims.Where(c => c.Type == "permission").Select(c => c.Value));
        Assert.Equal("true", jwt.GetClaim("super_admin").Value);

        var refresh = data.GetProperty("refreshToken").GetString()!;
        var stored = await WithDbAsync(db => db.RefreshTokens.SingleAsync());
        Assert.Equal(user.Id, stored.UserId);
        Assert.NotEqual(refresh, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);
        Assert.Equal("galaxy-test/1.0", stored.UserAgent);
        Assert.True(stored.ExpiresAt > DateTimeOffset.UtcNow.AddDays(6));
        Assert.NotNull((await WithDbAsync(db => db.Users.SingleAsync(u => u.Id == user.Id))).LastLoginAt);
    }

    [Fact]
    public async Task Login_UnknownEmail_WrongPassword_AndInactiveUser_AllLookTheSame()
    {
        await AddUserAsync("a@test.local");
        await AddUserAsync("off@test.local", isActive: false);

        var unknown = await LoginAsync("nobody@test.local");
        var wrong = await LoginAsync("a@test.local", "wrong-password");
        var inactive = await LoginAsync("off@test.local");

        var bodies = new List<JsonElement>();
        foreach (var r in new[] { unknown, wrong, inactive })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
            bodies.Add(await ReadJsonAsync(r));
        }
        Assert.All(bodies, b => Assert.Equal("INVALID_CREDENTIALS", b.GetProperty("code").GetString()));
        Assert.All(bodies, b => Assert.Equal("อีเมลหรือรหัสผ่านไม่ถูกต้อง", b.GetProperty("message").GetString()));
        Assert.Equal(0, await WithDbAsync(db => db.RefreshTokens.CountAsync()));
    }

    [Fact]
    public async Task Login_LocksAfterFiveWrongPasswords_ThenWorksAfterTheLockExpires()
    {
        var user = await AddUserAsync("lock@test.local");

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync("lock@test.local", "wrong-password")).StatusCode);
        }

        // ล็อกแล้ว: แม้รหัสผ่านถูกก็เข้าไม่ได้
        var locked = await LoginAsync("lock@test.local");
        Assert.Equal(HttpStatusCode.Locked, locked.StatusCode);
        Assert.Equal("ACCOUNT_LOCKED", (await ReadJsonAsync(locked)).GetProperty("code").GetString());
        var row = await WithDbAsync(db => db.Users.SingleAsync(u => u.Id == user.Id));
        Assert.True(row.LockedUntil > DateTimeOffset.UtcNow.AddMinutes(14));
        Assert.Equal(0, row.FailedLoginCount);

        // หมดเวลาล็อก
        await WithDbAsync(async db =>
        {
            await db.Users.Where(u => u.Id == user.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.LockedUntil, DateTimeOffset.UtcNow.AddMinutes(-1)));
            return 0;
        });
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync("lock@test.local")).StatusCode);
        Assert.Null((await WithDbAsync(db => db.Users.SingleAsync(u => u.Id == user.Id))).LockedUntil);
    }

    [Fact]
    public async Task Login_SuccessResetsTheWrongPasswordCount()
    {
        var user = await AddUserAsync("reset@test.local");
        for (var i = 0; i < 4; i++) await LoginAsync("reset@test.local", "wrong-password");

        await LoginAsync("reset@test.local");

        Assert.Equal(0, (await WithDbAsync(db => db.Users.SingleAsync(u => u.Id == user.Id))).FailedLoginCount);
    }

    [Fact]
    public async Task Login_MissingFields_Returns400()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("email", out _));
        Assert.True(errors.TryGetProperty("password", out _));
    }

    // ===== POST /auth/refresh =====

    [Fact]
    public async Task Refresh_RotatesTheToken_AndTheOldOneIsRevoked()
    {
        await AddUserAsync("r@test.local");
        var first = await LoginDataAsync("r@test.local");

        var response = await RefreshAsync(first.GetProperty("refreshToken").GetString()!);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var second = (await ReadJsonAsync(response)).GetProperty("data");
        Assert.NotEqual(first.GetProperty("refreshToken").GetString(), second.GetProperty("refreshToken").GetString());
        Assert.False(string.IsNullOrEmpty(second.GetProperty("accessToken").GetString()));

        var rows = await WithDbAsync(db => db.RefreshTokens.OrderBy(x => x.CreatedAt).ToListAsync());
        Assert.Equal(2, rows.Count);
        Assert.NotNull(rows[0].RevokedAt);
        Assert.Null(rows[1].RevokedAt);
        Assert.Equal(rows[0].FamilyId, rows[1].FamilyId);

        // token ใหม่ใช้ต่อได้
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(second.GetProperty("refreshToken").GetString()!)).StatusCode);
    }

    [Fact]
    public async Task Refresh_ReusingAnOldToken_RevokesTheWholeFamily()
    {
        await AddUserAsync("r@test.local");
        var first = (await LoginDataAsync("r@test.local")).GetProperty("refreshToken").GetString()!;
        var second = (await ReadJsonAsync(await RefreshAsync(first))).GetProperty("data").GetProperty("refreshToken").GetString()!;

        var reuse = await RefreshAsync(first);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal("SESSION_EXPIRED", (await ReadJsonAsync(reuse)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(second)).StatusCode);
        Assert.True((await WithDbAsync(db => db.RefreshTokens.ToListAsync())).All(x => x.RevokedAt is not null));
    }

    [Fact]
    public async Task Refresh_UnknownExpiredOrInactiveUser_Returns401()
    {
        var user = await AddUserAsync("r@test.local");
        var token = (await LoginDataAsync("r@test.local")).GetProperty("refreshToken").GetString()!;

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync("not-a-real-token")).StatusCode);

        await WithDbAsync(async db =>
        {
            await db.RefreshTokens.ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, DateTimeOffset.UtcNow.AddMinutes(-1)));
            return 0;
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(token)).StatusCode);

        // ผู้ใช้ถูกปิดใช้งานหลัง login
        await WithDbAsync(async db =>
        {
            await db.RefreshTokens.ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, DateTimeOffset.UtcNow.AddDays(1)));
            await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
            return 0;
        });
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(token)).StatusCode);
        Assert.NotNull((await WithDbAsync(db => db.RefreshTokens.SingleAsync())).RevokedAt);
    }

    [Fact]
    public async Task Refresh_MissingToken_Returns400()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/refresh", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("refreshToken", out _));
    }

    // ===== POST /auth/logout =====

    [Fact]
    public async Task Logout_RevokesTheFamily_AndIsSafeToCallAgain()
    {
        await AddUserAsync("o@test.local");
        var first = (await LoginDataAsync("o@test.local")).GetProperty("refreshToken").GetString()!;
        var second = (await ReadJsonAsync(await RefreshAsync(first))).GetProperty("data").GetProperty("refreshToken").GetString()!;

        var response = await LogoutAsync(second);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("ออกจากระบบสำเร็จ", body.GetProperty("message").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("data").ValueKind);
        Assert.True((await WithDbAsync(db => db.RefreshTokens.ToListAsync())).All(x => x.RevokedAt is not null));
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(second)).StatusCode);

        // เรียกซ้ำ และ token ที่ไม่มีจริง ก็ยังสำเร็จ
        Assert.Equal(HttpStatusCode.OK, (await LogoutAsync(second)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LogoutAsync("not-a-real-token")).StatusCode);
    }

    // ===== ตัวช่วย =====

    private Task<HttpResponseMessage> LogoutAsync(string refreshToken) =>
        Client.PostAsJsonAsync("/api/auth/logout", new { refreshToken });

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });

    private async Task<JsonElement> LoginDataAsync(string email) =>
        (await ReadJsonAsync(await LoginAsync(email))).GetProperty("data");

    private Task<HttpResponseMessage> LoginAsync(string email, string password = Password) =>
        Client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private Task<User> AddUserAsync(string email, bool isActive = true) =>
        WithDbAsync(async db =>
        {
            var user = new User { Name = "Test", Email = email, PasswordHash = "", IsActive = isActive };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return user;
        });
}
