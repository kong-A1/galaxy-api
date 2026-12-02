using galaxy_api.Data.Seed;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace galaxy_api.Tests;

// คำสั่ง seed ใส่ข้อมูลตั้งต้นครบ และรันซ้ำแล้วไม่ซ้ำ
public class SeedDataTests(ApiFactory factory) : ApiTestBase(factory)
{
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task Seed_CreatesSystemUserSuperAdminAndPermissions()
    {
        await SeedAsync();

        var user = await WithDbAsync(db => db.Users.SingleAsync(u => u.Email == SeedData.SystemUserEmail));
        Assert.False(user.IsActive);   // ล็อกอินไม่ได้
        Assert.Equal("!", user.PasswordHash);

        var role = await WithDbAsync(db => db.Roles.SingleAsync(r => r.Code == SeedData.SuperAdminRoleCode));
        Assert.True(role.IsSuperAdmin);
        Assert.True(role.IsSystem);
        Assert.True(role.IsActive);
        Assert.Equal(user.Id, role.CreatedBy);

        var codes = await WithDbAsync(db => db.Permissions.Select(p => p.Code).OrderBy(c => c).ToListAsync());
        Assert.Equal(SeedData.Permissions.Select(p => p.Code).Order(), codes);
    }

    [Fact]
    public async Task Seed_RunTwice_DoesNotDuplicate()
    {
        await SeedAsync();
        await SeedAsync();

        Assert.Equal(1, await WithDbAsync(db => db.Users.CountAsync()));
        Assert.Equal(1, await WithDbAsync(db => db.Roles.CountAsync()));
        Assert.Equal(SeedData.Permissions.Length, await WithDbAsync(db => db.Permissions.CountAsync()));
    }

    [Fact]
    public async Task Seed_KeepsExistingSuperAdminRole()
    {
        var existing = await AddRoleAsync(SeedData.SuperAdminRoleCode, "ชื่อเดิม", isSuperAdmin: true, isSystem: true);

        await SeedAsync();

        var role = await WithDbAsync(db => db.Roles.SingleAsync());
        Assert.Equal(existing.Id, role.Id);
        Assert.Equal("ชื่อเดิม", role.NameTh);
    }

    [Fact]
    public async Task SeededSuperAdminRole_CannotBeDeleted()
    {
        await SeedAsync();
        var role = await WithDbAsync(db => db.Roles.SingleAsync());

        var response = await Client.DeleteAsync($"/api/roles/{role.Id}");

        Assert.Equal(System.Net.HttpStatusCode.Conflict, response.StatusCode);
    }

    private async Task SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }
}
