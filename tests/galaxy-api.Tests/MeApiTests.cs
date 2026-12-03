using System.Net;
using System.Net.Http.Json;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// GET /api/me (ฐาน galaxy_test) ใช้ token จาก login จริง เพราะต้องรู้ว่าใครเรียก
public class MeApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private const string Password = "Passw0rd!";

    [Fact]
    public async Task ReturnsTheLoggedInUserWithRoles_AndNoPasswordData()
    {
        var role = await AddRoleAsync("staff", "พนักงาน", "Staff");
        var (user, token) = await LoginNewUserAsync(role.Id);

        var response = await CreateClient(token).GetAsync("/api/me");

        // ไม่ต้องมีสิทธิ์ใดๆ (staff ไม่มีสิทธิ์ผูกไว้)
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await ReadJsonAsync(response)).GetProperty("data");
        Assert.Equal(user.Id, data.GetProperty("id").GetGuid());
        Assert.Equal(user.Email, data.GetProperty("email").GetString());
        Assert.True(data.GetProperty("mustChangePassword").GetBoolean());
        Assert.Equal("staff", data.GetProperty("roles")[0].GetProperty("code").GetString());
        Assert.False(data.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task NoToken_OrATokenWithoutAUser_Returns401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await CreateClient(null).GetAsync("/api/me")).StatusCode);
        // token ที่ไม่มี sub
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client.GetAsync("/api/me")).StatusCode);
    }

    [Theory]
    [InlineData(true)]    // ถูกลบ
    [InlineData(false)]   // ถูกปิดใช้งาน
    public async Task UserDeletedOrDeactivatedAfterLogin_Returns401(bool delete)
    {
        var (user, token) = await LoginNewUserAsync();
        await WithDbAsync(async db =>
        {
            var row = await db.Users.SingleAsync(u => u.Id == user.Id);
            if (delete) db.Users.Remove(row);
            else row.IsActive = false;
            return await db.SaveChangesAsync();
        });

        var response = await CreateClient(token).GetAsync("/api/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("UNAUTHORIZED", (await ReadJsonAsync(response)).GetProperty("code").GetString());
    }

    private async Task<(User User, string Token)> LoginNewUserAsync(Guid? roleId = null)
    {
        var user = await WithDbAsync(async db =>
        {
            var u = new User { Name = "Test", Email = $"{Guid.NewGuid():N}@test.local", PasswordHash = "", MustChangePassword = true };
            u.PasswordHash = new PasswordHasher<User>().HashPassword(u, Password);
            db.Users.Add(u);
            await db.SaveChangesAsync();
            if (roleId is Guid id)
            {
                db.UserRoles.Add(new UserRole { UserId = u.Id, RoleId = id });
                await db.SaveChangesAsync();
            }
            return u;
        });

        var login = await CreateClient(null).PostAsJsonAsync("/api/auth/login", new { email = user.Email, password = Password });
        var token = (await ReadJsonAsync(login)).GetProperty("data").GetProperty("accessToken").GetString()!;

        return (user, token);
    }
}
