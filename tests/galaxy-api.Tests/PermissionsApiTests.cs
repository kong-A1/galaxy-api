using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Data.Seed;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace galaxy_api.Tests;

// Permission API และการกำหนด permission ให้ role (permission มาจาก seed)
public class PermissionsApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private readonly ApiFactory _factory = factory;

    // ===== GET /permissions =====

    [Fact]
    public async Task List_ReturnsSeededPermissions_OrderedByModuleThenCode()
    {
        await SeedAsync();

        var body = await ReadJsonAsync(await Client.GetAsync("/api/permissions?pageSize=100"));

        var codes = Codes(body);
        Assert.Equal(SeedData.Permissions.Length, body.GetProperty("meta").GetProperty("total").GetInt32());
        Assert.Equal(SeedData.Permissions.Select(p => p.Code)
            .OrderBy(c => c.Split(':')[0], StringComparer.Ordinal).ThenBy(c => c, StringComparer.Ordinal), codes);
    }

    [Theory]
    [InlineData("q=user", 4)]
    [InlineData("q=ดูบทบาท", 1)]
    [InlineData("q=VIEW", 5)]
    [InlineData("module=role", 4)]
    [InlineData("module=nothing", 0)]
    public async Task List_SearchAndModuleFilter(string query, int expected)
    {
        await SeedAsync();

        var body = await ReadJsonAsync(await Client.GetAsync($"/api/permissions?pageSize=100&{query}"));

        Assert.Equal(expected, body.GetProperty("meta").GetProperty("total").GetInt32());
    }

    // ===== GET /permissions/{id} =====

    [Fact]
    public async Task GetById_ReturnsPermission_Or404()
    {
        var id = await PermissionIdAsync("role:read");

        var data = (await ReadJsonAsync(await Client.GetAsync($"/api/permissions/{id}"))).GetProperty("data");
        Assert.Equal("role:read", data.GetProperty("code").GetString());
        Assert.Equal("role", data.GetProperty("module").GetString());

        var response = await Client.GetAsync($"/api/permissions/{Guid.NewGuid()}");
        var body = await AssertErrorAsync(response, HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.Equal("ไม่พบสิทธิ์", body.GetProperty("message").GetString());
    }

    // ===== PUT /permissions/{id} =====

    [Fact]
    public async Task Update_ChangesTextAndStatus_ButNotCode()
    {
        var id = await PermissionIdAsync("role:read");

        var response = await Client.PutAsJsonAsync($"/api/permissions/{id}",
            new { nameTh = "  ดูรายการบทบาท  ", description = "  ใช้ดูหน้า role  ", isActive = false });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("แก้ไขสิทธิ์สำเร็จ", body.GetProperty("message").GetString());
        var data = body.GetProperty("data");
        Assert.Equal("role:read", data.GetProperty("code").GetString());
        Assert.Equal("ดูรายการบทบาท", data.GetProperty("nameTh").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("nameEn").ValueKind);
        Assert.Equal("ใช้ดูหน้า role", data.GetProperty("description").GetString());
        Assert.False(data.GetProperty("isActive").GetBoolean());

        var inactive = await ReadJsonAsync(await Client.GetAsync("/api/permissions?isActive=false"));
        Assert.Equal(["role:read"], Codes(inactive));
    }

    [Fact]
    public async Task Update_Unknown_Returns404() =>
        await AssertErrorAsync(
            await Client.PutAsJsonAsync($"/api/permissions/{Guid.NewGuid()}", new { nameTh = "x", isActive = true }),
            HttpStatusCode.NotFound, "NOT_FOUND");

    [Fact]
    public async Task Update_MissingFields_Returns400()
    {
        var id = await PermissionIdAsync("role:read");

        var body = await AssertErrorAsync(await Client.PutAsJsonAsync($"/api/permissions/{id}", new { }),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.True(body.GetProperty("errors").TryGetProperty("nameTh", out _));
        Assert.True(body.GetProperty("errors").TryGetProperty("isActive", out _));
    }

    [Fact]
    public async Task NoCreateOrDelete_Returns405()
    {
        await SeedAsync();
        var id = await PermissionIdAsync("role:read");

        await AssertErrorAsync(await Client.PostAsJsonAsync("/api/permissions", new { code = "x:y" }),
            HttpStatusCode.MethodNotAllowed, "METHOD_NOT_ALLOWED");
        await AssertErrorAsync(await Client.DeleteAsync($"/api/permissions/{id}"),
            HttpStatusCode.MethodNotAllowed, "METHOD_NOT_ALLOWED");
    }

    // ===== PUT /roles/{id}/permissions =====

    [Fact]
    public async Task SetRolePermissions_ReplacesTheSet_AndGetRoleShowsThem()
    {
        var role = await AddRoleAsync("sales");
        var read = await PermissionIdAsync("role:read");
        var update = await PermissionIdAsync("role:update");
        var userRead = await PermissionIdAsync("user:read");

        var first = await Client.PutAsJsonAsync($"/api/roles/{role.Id}/permissions", new { permissionIds = new[] { read, update, read } });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(["role:read", "role:update"], PermissionCodes((await ReadJsonAsync(first)).GetProperty("data")));

        var second = await Client.PutAsJsonAsync($"/api/roles/{role.Id}/permissions", new { permissionIds = new[] { update, userRead } });
        Assert.Equal(["role:update", "user:read"], PermissionCodes((await ReadJsonAsync(second)).GetProperty("data")));

        var detail = (await ReadJsonAsync(await Client.GetAsync($"/api/roles/{role.Id}"))).GetProperty("data");
        Assert.Equal(["role:update", "user:read"], PermissionCodes(detail));

        var cleared = await Client.PutAsJsonAsync($"/api/roles/{role.Id}/permissions", new { permissionIds = Array.Empty<Guid>() });
        Assert.Empty(PermissionCodes((await ReadJsonAsync(cleared)).GetProperty("data")));
        Assert.False(await WithDbAsync(db => db.PermissionRoles.AnyAsync(pr => pr.RoleId == role.Id)));
    }

    [Fact]
    public async Task SetRolePermissions_UnknownPermission_Returns400_AndChangesNothing()
    {
        var role = await AddRoleAsync("sales");
        var read = await PermissionIdAsync("role:read");
        await Client.PutAsJsonAsync($"/api/roles/{role.Id}/permissions", new { permissionIds = new[] { read } });
        var unknown = Guid.NewGuid();

        var response = await Client.PutAsJsonAsync($"/api/roles/{role.Id}/permissions", new { permissionIds = new[] { unknown } });

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal($"ไม่พบสิทธิ์: {unknown}", body.GetProperty("errors").GetProperty("permissionIds")[0].GetString());
        var kept = await WithDbAsync(db => db.PermissionRoles.Where(pr => pr.RoleId == role.Id).Select(pr => pr.PermissionId).ToListAsync());
        Assert.Equal([read], kept);
    }

    [Fact]
    public async Task SetRolePermissions_SystemRole_Returns409()
    {
        var role = await AddRoleAsync("system_role", isSystem: true);

        await AssertErrorAsync(
            await Client.PutAsJsonAsync($"/api/roles/{role.Id}/permissions", new { permissionIds = Array.Empty<Guid>() }),
            HttpStatusCode.Conflict, "SYSTEM_PROTECTED");
    }

    [Fact]
    public async Task SetRolePermissions_UnknownRole_Returns404() =>
        await AssertErrorAsync(
            await Client.PutAsJsonAsync($"/api/roles/{Guid.NewGuid()}/permissions", new { permissionIds = Array.Empty<Guid>() }),
            HttpStatusCode.NotFound, "NOT_FOUND");

    // ===== ตัวช่วย =====

    private async Task SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }

    // seed ถ้ายังไม่มี แล้วคืน id ของ permission นั้น
    private async Task<Guid> PermissionIdAsync(string code)
    {
        await SeedAsync();
        return await WithDbAsync(db => db.Permissions.Where(p => p.Code == code).Select(p => p.Id).SingleAsync());
    }

    private static string[] Codes(JsonElement body) =>
        body.GetProperty("data").EnumerateArray().Select(p => p.GetProperty("code").GetString()!).ToArray();

    private static string[] PermissionCodes(JsonElement role) =>
        role.GetProperty("permissions").EnumerateArray().Select(p => p.GetProperty("code").GetString()!).ToArray();

    private static async Task<JsonElement> AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(code, body.GetProperty("code").GetString());
        return body;
    }
}
