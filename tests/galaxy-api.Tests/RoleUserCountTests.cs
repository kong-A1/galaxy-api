using System.Net;
using System.Net.Http.Json;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// userCount ของ role (ฐาน galaxy_test)
public class RoleUserCountTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task UserCounts_SplitActiveAndInactive_AndSkipDeletedUsers_InListAndDetail()
    {
        var staff = await AddRoleAsync("staff");
        var empty = await AddRoleAsync("empty");
        await AddUserAsync("a@test.local", staff.Id);
        await AddUserAsync("a2@test.local", staff.Id);
        await AddUserAsync("b@test.local", staff.Id, isActive: false);
        await AddUserAsync("c@test.local", staff.Id, softDeleted: true);

        var list = (await ReadJsonAsync(await Client.GetAsync("/api/roles"))).GetProperty("data");
        var counts = list.EnumerateArray().ToDictionary(
            r => r.GetProperty("code").GetString()!,
            r => (Active: r.GetProperty("activeUserCount").GetInt32(), Inactive: r.GetProperty("inactiveUserCount").GetInt32()));
        Assert.Equal((2, 1), counts["staff"]);
        Assert.Equal((0, 0), counts["empty"]);

        var detail = (await ReadJsonAsync(await Client.GetAsync($"/api/roles/{staff.Id}"))).GetProperty("data");
        Assert.Equal(2, detail.GetProperty("activeUserCount").GetInt32());
        Assert.Equal(1, detail.GetProperty("inactiveUserCount").GetInt32());

        // แก้ role แล้วตอบจำนวนปัจจุบัน และสร้างใหม่เป็น 0
        var updated = await Client.PutAsJsonAsync($"/api/roles/{staff.Id}", new { nameTh = "พนักงาน", isActive = true });
        Assert.Equal(2, (await ReadJsonAsync(updated)).GetProperty("data").GetProperty("activeUserCount").GetInt32());
        var created = await Client.PostAsJsonAsync("/api/roles", new { code = "fresh", nameTh = "ใหม่" });
        Assert.Equal(0, (await ReadJsonAsync(created)).GetProperty("data").GetProperty("inactiveUserCount").GetInt32());
        Assert.Equal(HttpStatusCode.OK, (await Client.DeleteAsync($"/api/roles/{empty.Id}")).StatusCode);
    }

    private Task AddUserAsync(string email, Guid roleId, bool isActive = true, bool softDeleted = false) =>
        WithDbAsync(async db =>
        {
            var user = new User { Name = email, Email = email, PasswordHash = "x", IsActive = isActive };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId });
            await db.SaveChangesAsync();
            if (softDeleted)
            {
                db.Users.Remove(user);
                await db.SaveChangesAsync();
            }
            return 0;
        });
}
