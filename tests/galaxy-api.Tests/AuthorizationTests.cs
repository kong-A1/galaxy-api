using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using galaxy_api.Authorization;
using galaxy_api.Controllers;
using galaxy_api.Data.Seed;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// บังคับ login และตรวจสิทธิ์ของทุก endpoint
public class AuthorizationTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Theory]
    [InlineData("/api/roles")]
    [InlineData("/api/users")]
    [InlineData("/api/permissions")]
    [InlineData("/api/master-menus")]
    public async Task NoToken_Returns401WithErrorBody(string url)
    {
        var response = await CreateClient(null).GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("UNAUTHORIZED", body.GetProperty("code").GetString());
        Assert.Equal("กรุณาเข้าสู่ระบบ", body.GetProperty("message").GetString());
    }

    // ทุก endpoint ขึ้นต้นด้วย /api: path เดิมที่ไม่มี /api ต้องไม่เจอ
    [Fact]
    public async Task Routes_StartWithApi()
    {
        Assert.Equal(HttpStatusCode.OK, (await Client.GetAsync("/api/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync("/roles")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.PostAsJsonAsync("/auth/login", new { })).StatusCode);
    }

    // หน้าหลัก หน้า login และสคริปต์ของ Swagger เปิดได้โดยไม่ต้อง login (เฉพาะ Development)
    [Theory]
    [InlineData("/", "Doc API Endpoint")]
    [InlineData("/login.html", "/api/auth/login")]
    [InlineData("/swagger-custom.js", "galaxySwagger")]
    public async Task DevelopmentPages_AreOpenWithoutToken(string url, string expectedText)
    {
        var response = await CreateClient(null).GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(expectedText, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task BadToken_Returns401()
    {
        var good = Factory.CreateToken(superAdmin: true);

        // ลายเซ็นถูกแก้, หมดอายุ, และไม่ใช่ token
        var tampered = good[..^3] + (good.EndsWith("AAA") ? "BBB" : "AAA");
        var expired = Factory.CreateToken(superAdmin: true, lifetime: TimeSpan.FromMinutes(-5));

        foreach (var token in new[] { tampered, expired, "garbage" })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await CreateClient(token).GetAsync("/api/roles")).StatusCode);
        }
    }

    [Fact]
    public async Task Token_WithOnlySomePermissions_Gets403ForTheRest()
    {
        var client = CreateClient(Factory.CreateToken(["role:read"]));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/roles")).StatusCode);

        var forbidden = await client.PostAsJsonAsync("/api/roles", new { code = "x", nameTh = "x" });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal("FORBIDDEN", (await ReadJsonAsync(forbidden)).GetProperty("code").GetString());
        Assert.Equal(0, await WithDbAsync(db => db.Roles.CountAsync()));

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/master-menus")).StatusCode);
    }

    [Fact]
    public async Task AuthEndpoints_AreOpenWithoutToken()
    {
        var response = await CreateClient(null).PostAsJsonAsync("/api/auth/login", new { email = "x@test.local", password = "x" });

        // ถึง service แล้ว (ไม่ใช่ถูกปฏิเสธเพราะไม่มี token)
        Assert.Equal("INVALID_CREDENTIALS", (await ReadJsonAsync(response)).GetProperty("code").GetString());
    }

    // ทดสอบตั้งแต่ login จริงจนใช้ token จริง และ created_by ถูกเติมจาก token
    [Fact]
    public async Task RealLoginToken_Works_AndFillsCreatedBy()
    {
        var role = await AddRoleAsync("boss", isSuperAdmin: true);
        var user = await WithDbAsync(async db =>
        {
            var u = new User { Name = "Boss", Email = "boss@test.local", PasswordHash = "" };
            u.PasswordHash = new PasswordHasher<User>().HashPassword(u, "Passw0rd!");
            db.Users.Add(u);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = u.Id, RoleId = role.Id });
            await db.SaveChangesAsync();
            return u;
        });
        var anonymous = CreateClient(null);

        var login = await anonymous.PostAsJsonAsync("/api/auth/login", new { email = "boss@test.local", password = "Passw0rd!" });
        var token = (await ReadJsonAsync(login)).GetProperty("data").GetProperty("accessToken").GetString()!;

        var client = CreateClient(token);
        var created = await client.PostAsJsonAsync("/api/roles", new { code = "made_by_boss", nameTh = "ทดสอบ" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var row = await WithDbAsync(db => db.Roles.SingleAsync(r => r.Code == "made_by_boss"));
        Assert.Equal(user.Id, row.CreatedBy);
        Assert.Equal(user.Id, row.UpdatedBy);
    }

    // กันลืมใส่สิทธิ์เมื่อเพิ่ม endpoint ใหม่ และกันพิมพ์ชื่อสิทธิ์ผิด (/auth เปิดสาธารณะ และ /me ใช้แค่ login)
    [Fact]
    public void EveryAction_HasAKnownPermission_ExceptAuth()
    {
        var known = SeedData.Permissions.Select(p => p.Code).ToHashSet();

        var actions = typeof(ApiController).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(ApiController)) && !t.IsAbstract && t != typeof(AuthController) && t != typeof(MeController))
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes().OfType<HttpMethodAttribute>().Any())
            .ToList();

        Assert.NotEmpty(actions);
        foreach (var action in actions)
        {
            var policy = action.GetCustomAttributes().OfType<AuthorizeAttribute>().SingleOrDefault()?.Policy;
            Assert.True(policy is not null && policy.StartsWith(HasPermissionAttribute.Prefix),
                $"{action.DeclaringType!.Name}.{action.Name} has no [HasPermission]");
            Assert.Contains(policy![HasPermissionAttribute.Prefix.Length..], known);
        }
    }
}
