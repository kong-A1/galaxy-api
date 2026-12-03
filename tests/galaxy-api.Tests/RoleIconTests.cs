using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Data.Seed;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace galaxy_api.Tests;

// icon ของบทบาท (ฐาน galaxy_test)
public class RoleIconTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Icon_IsSavedTrimmed_ReturnedEverywhere_AndClearedWhenNotSentOnUpdate()
    {
        var created = await Client.PostAsJsonAsync("/api/roles", new { code = "staff", nameTh = "พนักงาน", icon = " IconUser " });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var role = (await ReadJsonAsync(created)).GetProperty("data");
        var id = role.GetProperty("id").GetGuid();
        Assert.Equal("IconUser", role.GetProperty("icon").GetString());

        var list = (await ReadJsonAsync(await Client.GetAsync("/api/roles"))).GetProperty("data");
        Assert.Equal("IconUser", list[0].GetProperty("icon").GetString());
        var detail = (await ReadJsonAsync(await Client.GetAsync($"/api/roles/{id}"))).GetProperty("data");
        Assert.Equal("IconUser", detail.GetProperty("icon").GetString());

        var userId = await WithDbAsync(async db =>
        {
            var user = new User { Name = "Test", Email = "icon@test.local", PasswordHash = "x" };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = id });
            await db.SaveChangesAsync();
            return user.Id;
        });
        var userData = (await ReadJsonAsync(await Client.GetAsync($"/api/users/{userId}"))).GetProperty("data");
        Assert.Equal("IconUser", userData.GetProperty("roles")[0].GetProperty("icon").GetString());

        // PUT แทนที่ทั้งชุด: ไม่ส่ง icon = ล้างค่า
        var updated = await Client.PutAsJsonAsync($"/api/roles/{id}", new { nameTh = "พนักงาน", isActive = true });
        Assert.Equal(JsonValueKind.Null, (await ReadJsonAsync(updated)).GetProperty("data").GetProperty("icon").ValueKind);
    }

    [Fact]
    public async Task IconTooLong_Returns400()
    {
        var response = await Client.PostAsJsonAsync("/api/roles", new { code = "staff", nameTh = "x", icon = new string('i', 51) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("icon", out _));
    }

    [Fact]
    public async Task Seed_GivesSuperAdminAnIcon()
    {
        using (var scope = Factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
        }

        var role = await WithDbAsync(db => db.Roles.SingleAsync(r => r.Code == SeedData.SuperAdminRoleCode));
        Assert.Equal("IconShieldCog", role.Icon);
    }
}
