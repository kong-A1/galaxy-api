using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// PUT /api/me/password (ฐาน galaxy_test) ใช้ token จาก login จริง เพราะต้องรู้ว่าใครเป็นคนเปลี่ยน
public class ChangePasswordApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Old = "OldPassw0rd!";
    private const string New = "NewPassw0rd!";

    [Fact]
    public async Task Success_ChangesThePassword_RevokesOldSessions_AndReturnsNewTokens()
    {
        var user = await AddUserAsync();
        var first = await LoginAsync(user.Email, Old);

        var response = await ChangeAsync(first.GetProperty("accessToken").GetString()!, Old, New);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("แก้ไขรหัสผ่านสำเร็จ", body.GetProperty("message").GetString());
        var fresh = body.GetProperty("data");
        Assert.False(string.IsNullOrEmpty(fresh.GetProperty("accessToken").GetString()));

        // รหัสเก่าใช้ไม่ได้ รหัสใหม่ใช้ได้
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(user.Email, Old)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, New)).StatusCode);

        // refresh token เดิมถูกยกเลิก แต่ชุดใหม่ที่ได้จากการเปลี่ยนรหัสใช้ต่อได้
        var oldRefresh = first.GetProperty("refreshToken").GetString();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = oldRefresh })).StatusCode);
        var newRefresh = fresh.GetProperty("refreshToken").GetString();
        Assert.Equal(HttpStatusCode.OK, (await Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = newRefresh })).StatusCode);

        var row = await WithDbAsync(db => db.Users.SingleAsync(u => u.Id == user.Id));
        Assert.False(row.MustChangePassword);
        Assert.NotNull(row.PasswordChangedAt);
    }

    [Fact]
    public async Task WrongCurrentPassword_Returns400_ChangesNothing_AndCountsAsAFailedAttempt()
    {
        var user = await AddUserAsync();
        var token = (await LoginAsync(user.Email, Old)).GetProperty("accessToken").GetString()!;

        var response = await ChangeAsync(token, "wrong-password", New);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("VALIDATION_FAILED", body.GetProperty("code").GetString());
        Assert.Equal("รหัสผ่านปัจจุบันไม่ถูกต้อง", body.GetProperty("errors").GetProperty("currentPassword")[0].GetString());

        var row = await WithDbAsync(db => db.Users.SingleAsync(u => u.Id == user.Id));
        Assert.Equal(1, row.FailedLoginCount);
        Assert.True(row.MustChangePassword);
        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, Old)).StatusCode);
    }

    [Fact]
    public async Task GuessingTheCurrentPassword_LocksTheAccount()
    {
        var user = await AddUserAsync();
        var token = (await LoginAsync(user.Email, Old)).GetProperty("accessToken").GetString()!;

        for (var i = 0; i < 5; i++) await ChangeAsync(token, "wrong-password", New);
        var locked = await ChangeAsync(token, Old, New);

        Assert.Equal(HttpStatusCode.Locked, locked.StatusCode);
        Assert.Equal("ACCOUNT_LOCKED", (await ReadJsonAsync(locked)).GetProperty("code").GetString());
    }

    [Theory]
    [InlineData(Old, "newPassword", "รหัสผ่านใหม่ต้องไม่ซ้ำกับรหัสผ่านปัจจุบัน")]
    [InlineData("short", "newPassword", null)]
    [InlineData("Passw0rd!Passw0rd!", "newPassword", null)]
    [InlineData("Passw0rd$", "newPassword", "รหัสผ่านใหม่มีรูปแบบไม่ถูกต้อง")]
    [InlineData("", "newPassword", null)]
    public async Task InvalidNewPassword_Returns400(string newPassword, string field, string? message)
    {
        var user = await AddUserAsync();
        var token = (await LoginAsync(user.Email, Old)).GetProperty("accessToken").GetString()!;

        var response = await ChangeAsync(token, Old, newPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty(field, out var list));
        if (message is not null) Assert.Equal(message, list[0].GetString());
        Assert.Equal(HttpStatusCode.OK, (await Login(user.Email, Old)).StatusCode);
    }

    [Fact]
    public async Task NoToken_OrATokenWithoutAUser_Returns401()
    {
        var body = new { currentPassword = Old, newPassword = New };

        Assert.Equal(HttpStatusCode.Unauthorized, (await CreateClient(null).PutAsJsonAsync("/api/me/password", body)).StatusCode);
        // token ที่ไม่มี sub (ไม่รู้ว่าเป็นใคร)
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.PutAsJsonAsync("/api/me/password", body)).StatusCode);
    }

    // ===== ตัวช่วย =====

    private Task<HttpResponseMessage> Login(string email, string password) =>
        CreateClient(null).PostAsJsonAsync("/api/auth/login", new { email, password });

    private async Task<JsonElement> LoginAsync(string email, string password) =>
        (await ReadJsonAsync(await Login(email, password))).GetProperty("data");

    private Task<HttpResponseMessage> ChangeAsync(string token, string currentPassword, string newPassword) =>
        CreateClient(token).PutAsJsonAsync("/api/me/password", new { currentPassword, newPassword });

    // ผู้ใช้ที่ต้องเปลี่ยนรหัสผ่านตอน login ครั้งแรก (เหมือนผู้ใช้ที่ admin สร้างให้)
    private Task<User> AddUserAsync() =>
        WithDbAsync(async db =>
        {
            var user = new User { Name = "Test", Email = $"{Guid.NewGuid():N}@test.local", PasswordHash = "", MustChangePassword = true };
            user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Old);
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return user;
        });
}
