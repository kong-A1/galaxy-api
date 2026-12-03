using System.Net;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// GET /api/me/menus: เมนูที่ผู้ใช้เห็นตามสิทธิ์ใน token (ฐาน galaxy_test)
public class MyMenusApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task NoToken_Returns401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await CreateClient(null).GetAsync("/api/me/menus")).StatusCode);

    [Fact]
    public async Task ShowsOnlyMenusWhosePermissionTheUserHas_AndParentsOfVisibleChildren()
    {
        // group (ไม่ผูกสิทธิ์) > roles (role:read), users (user:read)   other (menu:read)   secret (ไม่ผูกสิทธิ์)
        var group = await AddMenuAsync("group");
        await AddMenuAsync("roles", parent: group, permissions: ["role:read"], sortOrder: 2);
        await AddMenuAsync("users", parent: group, permissions: ["user:read"], sortOrder: 1);
        await AddMenuAsync("other", permissions: ["menu:read"]);
        await AddMenuAsync("secret");

        var menus = await GetMyMenusAsync(Factory.CreateToken(["role:read", "menu:read"]));

        Assert.Equal(["group>roles", "other"], menus);
    }

    // ทั้งเมนูบนสุดและเมนูย่อยเรียงตาม sortOrder (เท่ากันเรียงตาม code) ทั้งใน /me/menus และ /master-menus
    [Fact]
    public async Task MenusAreOrderedBySortOrderThenCode()
    {
        var c = await AddMenuAsync("c_menu", sortOrder: 30);
        await AddMenuAsync("a_menu", sortOrder: 20);
        await AddMenuAsync("b_menu", sortOrder: 20);
        await AddMenuAsync("z_menu", sortOrder: 10);
        await AddMenuAsync("child_3", parent: c, sortOrder: 3);
        await AddMenuAsync("child_1", parent: c, sortOrder: 1);
        await AddMenuAsync("child_2", parent: c, sortOrder: 2);
        string[] expected = ["z_menu", "a_menu", "b_menu", "c_menu>child_1", "c_menu>child_2", "c_menu>child_3"];

        Assert.Equal(expected, await GetMyMenusAsync(Factory.CreateToken(superAdmin: true)));

        var all = (await ReadJsonAsync(await Client.GetAsync("/api/master-menus"))).GetProperty("data");
        Assert.Equal(["z_menu", "a_menu", "b_menu", "c_menu"], all.EnumerateArray().Select(m => m.GetProperty("code").GetString()!));
    }

    [Fact]
    public async Task AMenuWithSeveralPermissions_NeedsOnlyOne()
    {
        await AddMenuAsync("report", permissions: ["role:read", "user:read"]);

        Assert.Equal(["report"], await GetMyMenusAsync(Factory.CreateToken(["user:read"])));
        Assert.Empty(await GetMyMenusAsync(Factory.CreateToken(["menu:read"])));
    }

    [Fact]
    public async Task SuperAdmin_SeesEveryActiveMenu_ButNotInactiveOnesOrTheirChildren()
    {
        var group = await AddMenuAsync("group");
        await AddMenuAsync("child", parent: group, sortOrder: 1);
        await AddMenuAsync("off", isActive: false);
        var offParent = await AddMenuAsync("off_parent", isActive: false, sortOrder: 5);
        await AddMenuAsync("orphan_child", parent: offParent, permissions: ["role:read"]);

        Assert.Equal(["group>child"], await GetMyMenusAsync(Factory.CreateToken(superAdmin: true)));

        // คนทั่วไปที่มีสิทธิ์ก็ไม่เห็นเมนูที่ปิด หรือเมนูย่อยของแม่ที่ปิด
        Assert.Empty(await GetMyMenusAsync(Factory.CreateToken(["role:read"])));
    }

    [Fact]
    public async Task InactivePermission_DoesNotShowTheMenu()
    {
        await AddMenuAsync("report", permissions: ["role:read"]);
        await WithDbAsync(async db =>
        {
            await db.Permissions.ExecuteUpdateAsync(s => s.SetProperty(p => p.IsActive, false));
            return 0;
        });

        Assert.Empty(await GetMyMenusAsync(Factory.CreateToken(["role:read"])));
    }

    // ===== ตัวช่วย =====

    // ตอบเป็นข้อความ เช่น "group>child" หรือ "other" (เมนูแม่ตามด้วยเมนูย่อยทีละตัว)
    private async Task<string[]> GetMyMenusAsync(string token)
    {
        var response = await CreateClient(token).GetAsync("/api/me/menus");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var data = (await ReadJsonAsync(response)).GetProperty("data");
        return data.EnumerateArray().SelectMany(top =>
        {
            var code = top.GetProperty("code").GetString()!;
            var children = top.GetProperty("children").EnumerateArray().Select(c => c.GetProperty("code").GetString()!).ToList();
            return children.Count == 0 ? [code] : children.Select(c => $"{code}>{c}");
        }).ToArray();
    }

    private Task<Guid> AddMenuAsync(
        string code, Guid? parent = null, string[]? permissions = null, int sortOrder = 0, bool isActive = true) =>
        WithDbAsync(async db =>
        {
            var menu = new MasterMenu { Code = code, NameTh = code, ParentId = parent, SortOrder = sortOrder, IsActive = isActive };
            db.MasterMenus.Add(menu);
            await db.SaveChangesAsync();

            foreach (var permissionCode in permissions ?? [])
            {
                var permission = await db.Permissions.SingleOrDefaultAsync(p => p.Code == permissionCode);
                if (permission is null)
                {
                    permission = new Permission { Code = permissionCode, NameTh = permissionCode, Module = permissionCode.Split(':')[0] };
                    db.Permissions.Add(permission);
                    await db.SaveChangesAsync();
                }
                db.MenuPermissions.Add(new MenuPermission { MenuId = menu.Id, PermissionId = permission.Id });
            }
            await db.SaveChangesAsync();
            return menu.Id;
        });
}
