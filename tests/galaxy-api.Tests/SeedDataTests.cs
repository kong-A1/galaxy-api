using System.Net.Http.Json;
using galaxy_api.Data.Seed;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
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

    [Fact]
    public async Task Seed_CreatesDefaultMenus()
    {
        await SeedAsync();

        var menus = await WithDbAsync(db => db.MasterMenus.ToListAsync());
        Assert.Equal(SeedData.Menus.Select(m => m.Code).Order(), menus.Select(m => m.Code).Order());
        var parent = menus.Single(m => m.ParentId is null);
        Assert.All(menus.Where(m => m != parent), m => Assert.Equal(parent.Id, m.ParentId));
        Assert.Equal(2, await WithDbAsync(db => db.MenuPermissions.CountAsync()));
        Assert.Equal(
            ["apps-admin-user-settings-roles", "apps-admin-user-settings-users"],
            menus.Where(m => m.ParentId is not null).OrderBy(m => m.SortOrder).Select(m => m.Route!));
    }

    // เมนูสมมติสำหรับ test
    private static readonly SeedMenu[] TestMenus =
    [
        new("group", null, "กลุ่ม", "Group", null, "IconGroup", 1, []),
        new("roles", "group", "บทบาท", "Roles", "/test/roles", null, 2, ["role:read", "permission:read"])
    ];

    [Fact]
    public async Task Seed_CreatesMenusWithParentAndPermissions()
    {
        await SeedAsync(TestMenus);
        await SeedAsync(TestMenus);

        var menus = await WithDbAsync(db => db.MasterMenus.OrderBy(m => m.SortOrder).ToListAsync());
        Assert.Equal(["group", "roles"], menus.Select(m => m.Code));
        Assert.Equal(menus[0].Id, menus[1].ParentId);

        var linked = await WithDbAsync(db => (
                from mp in db.MenuPermissions
                join p in db.Permissions on mp.PermissionId equals p.Id
                where mp.MenuId == menus[1].Id
                orderby p.Code
                select p.Code)
            .ToListAsync());
        Assert.Equal(["permission:read", "role:read"], linked);
        Assert.Equal(2, await WithDbAsync(db => db.MenuPermissions.CountAsync()));
    }

    [Fact]
    public async Task Seed_KeepsEditedMenu_AndDoesNotRestoreDeletedMenu()
    {
        await SeedAsync(TestMenus);
        await WithDbAsync(async db =>
        {
            var menus = await db.MasterMenus.ToListAsync();
            menus.Single(m => m.Code == "group").NameTh = "ชื่อใหม่";
            db.MasterMenus.Remove(menus.Single(m => m.Code == "roles"));
            return await db.SaveChangesAsync();
        });

        await SeedAsync(TestMenus);

        var menu = await WithDbAsync(db => db.MasterMenus.SingleAsync());
        Assert.Equal("ชื่อใหม่", menu.NameTh);
        Assert.Equal(2, await WithDbAsync(db => db.MasterMenus.IgnoreQueryFilters().CountAsync()));
    }

    [Fact]
    public async Task Seed_SkipsMenuWhoseRouteIsTaken()
    {
        await WithDbAsync(async db =>
        {
            db.MasterMenus.Add(new MasterMenu { Code = "manual", NameTh = "เพิ่มเอง", Route = "/test/roles" });
            return await db.SaveChangesAsync();
        });

        await SeedAsync(TestMenus);

        var codes = await WithDbAsync(db => db.MasterMenus.Select(m => m.Code).OrderBy(c => c).ToListAsync());
        Assert.Equal(["group", "manual"], codes);
    }

    [Fact]
    public async Task Seed_LinksEveryPermissionToSuperAdmin_Once()
    {
        await SeedAsync();
        await SeedAsync();

        var links = await WithDbAsync(db => (
                from pr in db.PermissionRoles
                join r in db.Roles on pr.RoleId equals r.Id
                where r.Code == SeedData.SuperAdminRoleCode
                select pr.PermissionId)
            .ToListAsync());

        Assert.Equal(SeedData.Permissions.Length, links.Count);
        Assert.Equal(links.Count, links.Distinct().Count());
    }

    private const string AdminEmail = "admin@test.local";
    private const string AdminPassword = "test-only-password";

    [Fact]
    public async Task Seed_CreatesFirstAdminWhoCanLogIn()
    {
        await SeedAsync(adminEmail: AdminEmail, adminPassword: AdminPassword);

        var response = await Client.PostAsJsonAsync("/api/auth/login",
            new { email = AdminEmail, password = AdminPassword });

        response.EnsureSuccessStatusCode();
        var user = (await ReadJsonAsync(response)).GetProperty("data").GetProperty("user");
        Assert.True(user.GetProperty("mustChangePassword").GetBoolean());
        var isSuperAdmin = await WithDbAsync(db => db.UserRoles.AnyAsync(ur =>
            db.Roles.Any(r => r.Id == ur.RoleId && r.IsSuperAdmin)));
        Assert.True(isSuperAdmin);
    }

    [Fact]
    public async Task Seed_SkipsFirstAdmin_WhenNotConfigured()
    {
        await SeedAsync(adminEmail: AdminEmail);

        Assert.Equal(1, await WithDbAsync(db => db.Users.CountAsync()));   // system user เท่านั้น
    }

    [Fact]
    public async Task Seed_SkipsFirstAdmin_WhenActiveSuperAdminExists()
    {
        await SeedAsync(adminEmail: AdminEmail, adminPassword: AdminPassword);

        await SeedAsync(adminEmail: "other@test.local", adminPassword: AdminPassword);

        Assert.Equal(2, await WithDbAsync(db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task Seed_RejectsShortAdminPassword()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            SeedAsync(adminEmail: AdminEmail, adminPassword: "short"));

        Assert.DoesNotContain("short", error.Message);
        Assert.Equal(1, await WithDbAsync(db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task Seed_RejectsInvalidAdminEmail()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            SeedAsync(adminEmail: "not-an-email", adminPassword: AdminPassword));

        Assert.DoesNotContain("not-an-email", error.Message);
        Assert.Equal(1, await WithDbAsync(db => db.Users.CountAsync()));
    }

    // ส่ง configuration เอง เพื่อไม่ให้ Seed:Admin* ใน user secrets ของเครื่องมีผลกับ test
    private async Task SeedAsync(SeedMenu[]? menus = null, string? adminEmail = null, string? adminPassword = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seed:AdminEmail"] = adminEmail,
                ["Seed:AdminPassword"] = adminPassword
            })
            .Build();

        using var scope = _factory.Services.CreateScope();
        var seeder = ActivatorUtilities.CreateInstance<DatabaseSeeder>(scope.ServiceProvider, (IConfiguration)configuration);
        await seeder.SeedAsync(menus);
    }
}
