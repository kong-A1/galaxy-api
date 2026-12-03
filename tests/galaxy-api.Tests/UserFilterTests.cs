using System.Net;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// GET /api/users?roleId=&departmentId= (ฐาน galaxy_test)
public class UserFilterTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task FiltersByRoleAndDepartment_AloneAndTogether()
    {
        var admin = await AddRoleAsync("admin");
        var staff = await AddRoleAsync("staff");
        var sales = await AddDepartmentAsync("sales");
        var it = await AddDepartmentAsync("it");
        await AddUserAsync("Anna", sales, admin.Id, staff.Id);
        await AddUserAsync("Bob", sales, staff.Id);
        await AddUserAsync("Carol", it, admin.Id);

        Assert.Equal(["Anna", "Carol"], await NamesAsync($"roleId={admin.Id}"));
        Assert.Equal(["Anna", "Bob"], await NamesAsync($"departmentId={sales}"));
        Assert.Equal(["Anna"], await NamesAsync($"roleId={admin.Id}&departmentId={sales}"));
        Assert.Equal(["Bob"], await NamesAsync($"roleId={staff.Id}&q=bo"));
        Assert.Empty(await NamesAsync($"roleId={Guid.NewGuid()}"));
        Assert.Empty(await NamesAsync($"departmentId={Guid.NewGuid()}"));

        // role ที่ถูกลบแล้วกรองไม่เจอใคร
        await WithDbAsync(async db =>
        {
            db.Roles.Remove(await db.Roles.SingleAsync(r => r.Id == admin.Id));
            return await db.SaveChangesAsync();
        });
        Assert.Empty(await NamesAsync($"roleId={admin.Id}"));
    }

    [Fact]
    public async Task IdThatIsNotAGuid_Returns400()
    {
        var response = await Client.GetAsync("/api/users?roleId=abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("roleId", out _));
    }

    private async Task<string[]> NamesAsync(string query) =>
        (await ReadJsonAsync(await Client.GetAsync($"/api/users?{query}"))).GetProperty("data").EnumerateArray()
            .Select(u => u.GetProperty("name").GetString()!).ToArray();

    private Task<Guid> AddDepartmentAsync(string code) =>
        WithDbAsync(async db =>
        {
            var department = new MasterDepartment { Code = code, NameTh = code };
            db.MasterDepartments.Add(department);
            await db.SaveChangesAsync();
            return department.Id;
        });

    private Task<Guid> AddUserAsync(string name, Guid departmentId, params Guid[] roleIds) =>
        WithDbAsync(async db =>
        {
            var user = new User { Name = name, Email = $"{name}@test.local", PasswordHash = "x", DepartmentId = departmentId };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            db.UserRoles.AddRange(roleIds.Select(id => new UserRole { UserId = user.Id, RoleId = id }));
            await db.SaveChangesAsync();
            return user.Id;
        });
}
