using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// โครงตาราง master_menus: name_en ไม่บังคับ, route ไม่ซ้ำ, is_active เก็บ false ได้
public class MenuSchemaTests(ApiFactory factory) : ApiTestBase(factory)
{
    private Task AddMenuAsync(string code, string? route = null, string? nameEn = null, bool isActive = true) =>
        WithDbAsync(async db =>
        {
            db.MasterMenus.Add(new MasterMenu { Code = code, NameTh = code, NameEn = nameEn, Route = route, IsActive = isActive });
            return await db.SaveChangesAsync();
        });

    [Fact]
    public async Task EnglishNameIsOptional()
    {
        await AddMenuAsync("home", nameEn: null);

        var menu = await WithDbAsync(db => db.MasterMenus.SingleAsync());
        Assert.Null(menu.NameEn);
    }

    [Fact]
    public async Task IsActiveFalseIsStored()
    {
        await AddMenuAsync("hidden", isActive: false);

        Assert.False(await WithDbAsync(db => db.MasterMenus.Select(m => m.IsActive).SingleAsync()));
    }

    [Fact]
    public async Task DuplicateRoute_IsRejectedByTheDatabase()
    {
        await AddMenuAsync("roles", "/api/roles");

        await Assert.ThrowsAsync<DbUpdateException>(() => AddMenuAsync("roles_copy", "/api/roles"));
    }

    [Fact]
    public async Task MenusWithoutRoute_CanRepeat()
    {
        await AddMenuAsync("group_a");
        await AddMenuAsync("group_b");

        Assert.Equal(2, await WithDbAsync(db => db.MasterMenus.CountAsync()));
    }

    [Fact]
    public async Task RouteOfDeletedMenu_CanBeReused()
    {
        await AddMenuAsync("roles", "/api/roles");
        await WithDbAsync(async db =>
        {
            db.MasterMenus.Remove(await db.MasterMenus.SingleAsync()); // AuditInterceptor เปลี่ยนเป็น soft delete
            return await db.SaveChangesAsync();
        });

        await AddMenuAsync("roles_new", "/api/roles");

        Assert.Equal(1, await WithDbAsync(db => db.MasterMenus.CountAsync()));
    }
}
