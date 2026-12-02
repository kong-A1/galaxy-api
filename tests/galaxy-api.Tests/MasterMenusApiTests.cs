using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Data.Seed;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace galaxy_api.Tests;

// ยิง Master menu API ผ่าน HTTP กับฐาน galaxy_test
public class MasterMenusApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task Create_ThenGet_ReturnsMenuWithPermissions()
    {
        var read = await PermissionIdAsync("menu:read");

        var created = await Client.PostAsJsonAsync("/api/master-menus", new
        {
            code = "settings", nameTh = " ตั้งค่า ", route = "/settings", icon = "gear", sortOrder = 5, permissionIds = new[] { read, read }
        });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var data = (await ReadJsonAsync(created)).GetProperty("data");
        Assert.Equal("ตั้งค่า", data.GetProperty("nameTh").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("nameEn").ValueKind);
        Assert.True(data.GetProperty("isActive").GetBoolean());
        Assert.Equal(["menu:read"], PermissionCodes(data));

        var got = await Client.GetAsync($"/api/master-menus/{data.GetProperty("id").GetGuid()}");
        Assert.Equal(["menu:read"], PermissionCodes((await ReadJsonAsync(got)).GetProperty("data")));
    }

    [Fact]
    public async Task List_ReturnsTree_ChildrenOrderedBySortOrder()
    {
        var parent = await CreateAsync("system", sortOrder: 2);
        await CreateAsync("other", sortOrder: 1);
        await CreateAsync("users", parent, sortOrder: 20);
        await CreateAsync("roles", parent, sortOrder: 10);

        var data = (await ReadJsonAsync(await Client.GetAsync("/api/master-menus"))).GetProperty("data");

        Assert.Equal(["other", "system"], data.EnumerateArray().Select(x => x.GetProperty("code").GetString()!).ToArray());
        var children = data[1].GetProperty("children").EnumerateArray().Select(x => x.GetProperty("code").GetString()!).ToArray();
        Assert.Equal(["roles", "users"], children);
    }

    [Theory]
    [InlineData("code")]
    [InlineData("route")]
    public async Task Create_DuplicateCodeOrRoute_Returns409(string field)
    {
        await CreateAsync("home", route: "/home");

        var response = await Client.PostAsJsonAsync("/api/master-menus", new
        {
            code = field == "code" ? "home" : "home2",
            nameTh = "หน้าแรก",
            route = field == "route" ? "/home" : "/home2"
        });

        var body = await AssertErrorAsync(response, HttpStatusCode.Conflict, "ALREADY_EXISTS");
        Assert.Equal(field == "code" ? "ค่าที่ซ้ำ: home" : "ค่าที่ซ้ำ: /home", body.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Create_InvalidParentOrPermission_Returns400_AndSavesNothing()
    {
        var top = await CreateAsync("top");
        var sub = await CreateAsync("sub", top);
        var unknown = Guid.NewGuid();

        var deep = await Client.PostAsJsonAsync("/api/master-menus", new { code = "deep", nameTh = "x", parentId = sub });
        var body = await AssertErrorAsync(deep, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal("เมนูแม่ต้องเป็นเมนูระดับบนสุด และเลือกตัวเองไม่ได้", body.GetProperty("errors").GetProperty("parentId")[0].GetString());

        var noParent = await Client.PostAsJsonAsync("/api/master-menus", new { code = "x1", nameTh = "x", parentId = unknown });
        body = await AssertErrorAsync(noParent, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal($"ไม่พบเมนู: {unknown}", body.GetProperty("errors").GetProperty("parentId")[0].GetString());

        var noPermission = await Client.PostAsJsonAsync("/api/master-menus", new { code = "x2", nameTh = "x", permissionIds = new[] { unknown } });
        body = await AssertErrorAsync(noPermission, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal($"ไม่พบสิทธิ์: {unknown}", body.GetProperty("errors").GetProperty("permissionIds")[0].GetString());

        Assert.Equal(2, await WithDbAsync(db => db.MasterMenus.CountAsync()));
    }

    [Fact]
    public async Task Create_InvalidFields_Returns400WithCamelCaseErrors()
    {
        var response = await Client.PostAsJsonAsync("/api/master-menus", new { code = "Bad Code", nameTh = "", sortOrder = -1 });

        var errors = (await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED")).GetProperty("errors");
        Assert.True(errors.TryGetProperty("code", out _));
        Assert.True(errors.TryGetProperty("nameTh", out _));
        Assert.True(errors.TryGetProperty("sortOrder", out _));
    }

    [Fact]
    public async Task Update_ReplacesEverything_IncludingPermissionsAndIsActive()
    {
        var read = await PermissionIdAsync("menu:read");
        var update = await PermissionIdAsync("menu:update");
        var id = await CreateAsync("home", permissionIds: [read]);

        var response = await Client.PutAsJsonAsync($"/api/master-menus/{id}", new
        {
            nameTh = "หน้าแรกใหม่", nameEn = "Home", route = "/new", sortOrder = 3, isActive = false, permissionIds = new[] { update }
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await ReadJsonAsync(response)).GetProperty("data");
        Assert.Equal("home", data.GetProperty("code").GetString());
        Assert.Equal("Home", data.GetProperty("nameEn").GetString());
        Assert.False(data.GetProperty("isActive").GetBoolean());
        Assert.Equal(["menu:update"], PermissionCodes(data));
    }

    [Fact]
    public async Task Update_MenuWithChildren_CannotBecomeChild_AndCannotBeItsOwnParent()
    {
        var a = await CreateAsync("a");
        await CreateAsync("a1", a);
        var b = await CreateAsync("b");

        var underB = await Client.PutAsJsonAsync($"/api/master-menus/{a}", new { nameTh = "a", isActive = true, parentId = b });
        var body = await AssertErrorAsync(underB, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal("เมนูนี้มีเมนูย่อยอยู่ จึงย้ายไปเป็นเมนูย่อยไม่ได้", body.GetProperty("errors").GetProperty("parentId")[0].GetString());

        var self = await Client.PutAsJsonAsync($"/api/master-menus/{b}", new { nameTh = "b", isActive = true, parentId = b });
        await AssertErrorAsync(self, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
    }

    [Fact]
    public async Task Delete_MenuWithChildren_Returns409_ThenDeletesChildrenFirst_AndCodeCanBeReused()
    {
        var parent = await CreateAsync("parent");
        var child = await CreateAsync("child", parent);

        await AssertErrorAsync(await Client.DeleteAsync($"/api/master-menus/{parent}"), HttpStatusCode.Conflict, "IN_USE");

        var deletedChild = await Client.DeleteAsync($"/api/master-menus/{child}");
        Assert.Equal(HttpStatusCode.OK, deletedChild.StatusCode);
        Assert.Equal("child", (await ReadJsonAsync(deletedChild)).GetProperty("data").GetProperty("code").GetString());

        Assert.Equal(HttpStatusCode.OK, (await Client.DeleteAsync($"/api/master-menus/{parent}")).StatusCode);
        await AssertErrorAsync(await Client.GetAsync($"/api/master-menus/{parent}"), HttpStatusCode.NotFound, "NOT_FOUND");

        await CreateAsync("parent");
    }

    [Fact]
    public async Task UnknownMenu_Returns404()
    {
        var id = Guid.NewGuid();
        await AssertErrorAsync(await Client.GetAsync($"/api/master-menus/{id}"), HttpStatusCode.NotFound, "NOT_FOUND");
        await AssertErrorAsync(await Client.PutAsJsonAsync($"/api/master-menus/{id}", new { nameTh = "x", isActive = true }), HttpStatusCode.NotFound, "NOT_FOUND");
        await AssertErrorAsync(await Client.DeleteAsync($"/api/master-menus/{id}"), HttpStatusCode.NotFound, "NOT_FOUND");
    }

    // ===== ตัวช่วย =====

    private async Task<Guid> CreateAsync(
        string code, Guid? parentId = null, string? route = null, int sortOrder = 0, Guid[]? permissionIds = null)
    {
        var response = await Client.PostAsJsonAsync("/api/master-menus", new
        {
            code, nameTh = code, route, sortOrder, parentId, permissionIds = permissionIds ?? []
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ReadJsonAsync(response)).GetProperty("data").GetProperty("id").GetGuid();
    }

    // seed ถ้ายังไม่มี แล้วคืน id ของ permission นั้น
    private async Task<Guid> PermissionIdAsync(string code)
    {
        using (var scope = _factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
        }
        return await WithDbAsync(db => db.Permissions.Where(p => p.Code == code).Select(p => p.Id).SingleAsync());
    }

    private static string[] PermissionCodes(JsonElement menu) =>
        menu.GetProperty("permissions").EnumerateArray().Select(p => p.GetProperty("code").GetString()!).ToArray();

    private static async Task<JsonElement> AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(code, body.GetProperty("code").GetString());
        return body;
    }
}
