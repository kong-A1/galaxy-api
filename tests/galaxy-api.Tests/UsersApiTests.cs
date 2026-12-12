using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Data.Seed;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace galaxy_api.Tests;

// ยิง User API ผ่าน HTTP กับฐาน galaxy_test (ข้อมูลถูกล้างก่อนทุก test)
public class UsersApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private readonly ApiFactory _factory = factory;
    private const string Password = "Passw0rd!";

    // ===== POST /users =====

    [Fact]
    public async Task Create_ReturnsUserWithRoles_AndNeverThePassword()
    {
        var role = await AddRoleAsync("sales", "ฝ่ายขาย");

        var response = await CreateAsync("  สมชาย ใจดี  ", "  Somchai@Example.com  ", [role.Id]);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("สร้างผู้ใช้สำเร็จ", body.GetProperty("message").GetString());

        var data = body.GetProperty("data");
        Assert.Equal("สมชาย ใจดี", data.GetProperty("name").GetString());
        Assert.Equal("Somchai@Example.com", data.GetProperty("email").GetString());
        Assert.True(data.GetProperty("isActive").GetBoolean());
        Assert.True(data.GetProperty("mustChangePassword").GetBoolean());
        Assert.Equal("sales", data.GetProperty("roles")[0].GetProperty("code").GetString());
        Assert.False(data.TryGetProperty("password", out _));
        Assert.False(data.TryGetProperty("passwordHash", out _));
    }

    [Fact]
    public async Task Create_StoresAHashThatVerifies()
    {
        var id = await CreateAndGetIdAsync("hash@test.local");

        var user = await WithDbAsync(db => db.Users.SingleAsync(u => u.Id == id));
        Assert.NotEqual(Password, user.PasswordHash);

        using var scope = _factory.Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, user.PasswordHash, Password));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, user.PasswordHash, "wrong-password"));
    }

    [Fact]
    public async Task Create_EmailDifferingOnlyInCase_Returns409()
    {
        await CreateAndGetIdAsync("same@test.local");

        var response = await CreateAsync("Other", "SAME@test.local", []);

        var body = await AssertErrorAsync(response, HttpStatusCode.Conflict, "ALREADY_EXISTS");
        Assert.Equal("ผู้ใช้นี้มีอยู่แล้ว", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Create_EmailOfDeletedUser_CanBeReused()
    {
        var id = await CreateAndGetIdAsync("reuse@test.local");
        await Client.DeleteAsync($"/api/users/{id}");

        Assert.Equal(HttpStatusCode.Created, (await CreateAsync("New", "reuse@test.local", [])).StatusCode);
    }

    [Fact]
    public async Task Create_SystemUserEmail_Returns409()
    {
        await SeedAsync();

        await AssertErrorAsync(await CreateAsync("Fake", SeedData.SystemUserEmail, []), HttpStatusCode.Conflict, "ALREADY_EXISTS");
    }

    [Fact]
    public async Task Create_UnknownRole_Returns400_AndSavesNothing()
    {
        var unknown = Guid.NewGuid();

        var response = await CreateAsync("Somchai", "unknown-role@test.local", [unknown]);

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal($"ไม่พบบทบาท: {unknown}", body.GetProperty("errors").GetProperty("roleIds")[0].GetString());
        Assert.False(await WithDbAsync(db => db.Users.AnyAsync()));
    }

    [Fact]
    public async Task Create_DeletedRole_IsUnknown()
    {
        var role = await AddRoleAsync("old_role");
        await Client.DeleteAsync($"/api/roles/{role.Id}");

        await AssertErrorAsync(await CreateAsync("Somchai", "deleted-role@test.local", [role.Id]),
            HttpStatusCode.BadRequest, "VALIDATION_FAILED");
    }

    [Theory]
    [InlineData("""{"name":"A","email":"not-an-email","password":"Passw0rd!","roleIds":[]}""", "email", "อีเมลมีรูปแบบไม่ถูกต้อง")]
    [InlineData("""{"name":"A","email":"a@test.local","password":"short","roleIds":[]}""", "password", "รหัสผ่านต้องมี 8–16 ตัวอักษร")]
    [InlineData("""{"name":"A","email":"a@test.local","password":"Passw0rd!Passw0rd!","roleIds":[]}""", "password", "รหัสผ่านต้องมี 8–16 ตัวอักษร")]
    [InlineData("""{"name":"A","email":"a@test.local","password":"Passw0rd$","roleIds":[]}""", "password", "รหัสผ่านมีรูปแบบไม่ถูกต้อง")]
    [InlineData("""{"name":"A","email":"a@test.local","password":"Pass w0rd!","roleIds":[]}""", "password", "รหัสผ่านมีรูปแบบไม่ถูกต้อง")]
    [InlineData("""{"email":"a@test.local","password":"Passw0rd!","roleIds":[]}""", "name", "กรุณากรอกชื่อ")]
    [InlineData("""{"name":"A","email":"a@test.local","roleIds":[]}""", "password", "กรุณากรอกรหัสผ่าน")]
    public async Task Create_InvalidBody_Returns400(string json, string field, string message)
    {
        var response = await Client.PostAsync("/api/users", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Contains(message, body.GetProperty("errors").GetProperty(field).EnumerateArray().Select(e => e.GetString()));
    }

    // ===== GET /users =====

    [Fact]
    public async Task List_HidesSystemUser_SearchesAndPages()
    {
        await SeedAsync();
        await CreateAndGetIdAsync("anna@test.local", "Anna");
        await CreateAndGetIdAsync("bob@test.local", "Bob");
        var carol = await CreateAndGetIdAsync("carol@shop.local", "Carol");
        await Client.PutAsJsonAsync($"/api/users/{carol}", new { name = "Carol", email = "carol@shop.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = false, roleIds = Array.Empty<Guid>() });

        Assert.Equal(["Carol", "Bob", "Anna"], await NamesAsync("/api/users"));   // สร้างล่าสุดขึ้นก่อน
        Assert.Equal(["Carol"], await NamesAsync("/api/users?q=SHOP"));
        Assert.Equal(["Bob"], await NamesAsync("/api/users?q=bo"));
        Assert.Equal(["Carol"], await NamesAsync("/api/users?isActive=false"));
        Assert.Equal(["Bob"], await NamesAsync("/api/users?page=2&pageSize=1"));
        Assert.Empty(await NamesAsync("/api/users?q=system"));
    }

    // ===== GET /users/{id} =====

    [Fact]
    public async Task GetById_ReturnsUser_AndHidesDeletedRoles()
    {
        var kept = await AddRoleAsync("kept");
        var removed = await AddRoleAsync("removed");
        var id = await CreateAndGetIdAsync("roles@test.local", roleIds: [kept.Id, removed.Id]);
        // ลบ role ตรงในฐาน (API ลบ role ที่ยังมีผู้ใช้ไม่ได้)
        await WithDbAsync(async db =>
        {
            db.Roles.Remove(await db.Roles.SingleAsync(r => r.Id == removed.Id));
            return await db.SaveChangesAsync();
        });

        var data = (await ReadJsonAsync(await Client.GetAsync($"/api/users/{id}"))).GetProperty("data");

        Assert.Equal(["kept"], data.GetProperty("roles").EnumerateArray().Select(r => r.GetProperty("code").GetString()));
    }

    [Fact]
    public async Task GetById_UnknownOrSystemUser_Returns404()
    {
        await SeedAsync();
        var systemId = await WithDbAsync(db => db.Users.Where(u => u.Email == SeedData.SystemUserEmail).Select(u => u.Id).SingleAsync());

        await AssertErrorAsync(await Client.GetAsync($"/api/users/{Guid.NewGuid()}"), HttpStatusCode.NotFound, "NOT_FOUND");
        var body = await AssertErrorAsync(await Client.GetAsync($"/api/users/{systemId}"), HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.Equal("ไม่พบผู้ใช้", body.GetProperty("message").GetString());
    }

    // ===== PUT /users/{id} =====

    [Fact]
    public async Task Update_ChangesFields_AndReplacesRoles()
    {
        var a = await AddRoleAsync("a_role");
        var b = await AddRoleAsync("b_role");
        var id = await CreateAndGetIdAsync("update@test.local", roleIds: [a.Id]);

        var response = await Client.PutAsJsonAsync($"/api/users/{id}",
            new { name = " ใหม่ ", email = "new@test.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = false, roleIds = new[] { b.Id } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("แก้ไขผู้ใช้สำเร็จ", body.GetProperty("message").GetString());
        var data = body.GetProperty("data");
        Assert.Equal("ใหม่", data.GetProperty("name").GetString());
        Assert.Equal("new@test.local", data.GetProperty("email").GetString());
        Assert.False(data.GetProperty("isActive").GetBoolean());
        Assert.Equal(["b_role"], data.GetProperty("roles").EnumerateArray().Select(r => r.GetProperty("code").GetString()));

        var roleIds = await WithDbAsync(db => db.UserRoles.Where(ur => ur.UserId == id).Select(ur => ur.RoleId).ToListAsync());
        Assert.Equal([b.Id], roleIds);
    }

    [Fact]
    public async Task Update_KeepingOwnEmail_IsAllowed()
    {
        var id = await CreateAndGetIdAsync("own@test.local");

        var response = await Client.PutAsJsonAsync($"/api/users/{id}",
            new { name = "Renamed", email = "OWN@test.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = true, roleIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Update_EmailOfAnotherUser_Returns409()
    {
        await CreateAndGetIdAsync("taken@test.local");
        var id = await CreateAndGetIdAsync("me@test.local");

        var response = await Client.PutAsJsonAsync($"/api/users/{id}",
            new { name = "Me", email = "taken@test.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = true, roleIds = Array.Empty<Guid>() });

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "ALREADY_EXISTS");
    }

    [Fact]
    public async Task Update_SystemUser_Returns404()
    {
        await SeedAsync();
        var systemId = await WithDbAsync(db => db.Users.Select(u => u.Id).SingleAsync());

        var response = await Client.PutAsJsonAsync($"/api/users/{systemId}",
            new { name = "x", email = "x@test.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = true, roleIds = Array.Empty<Guid>() });

        await AssertErrorAsync(response, HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task Update_WithoutIsActive_Returns400()
    {
        var id = await CreateAndGetIdAsync("no-active@test.local");

        var response = await Client.PutAsJsonAsync($"/api/users/{id}", new { name = "x", email = "no-active@test.local", roleIds = Array.Empty<Guid>() });

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
    }

    // ===== กติกา super admin อย่างน้อย 1 คน =====

    [Fact]
    public async Task Update_DisablingLastSuperAdmin_Returns409()
    {
        var super = await AddRoleAsync("super", isSuperAdmin: true);
        var id = await CreateAndGetIdAsync("boss@test.local", roleIds: [super.Id]);

        var response = await Client.PutAsJsonAsync($"/api/users/{id}",
            new { name = "Boss", email = "boss@test.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = false, roleIds = new[] { super.Id } });

        var body = await AssertErrorAsync(response, HttpStatusCode.Conflict, "LAST_SUPER_ADMIN");
        Assert.Equal("ต้องมีผู้ใช้ที่เป็นผู้ดูแลสูงสุดและใช้งานได้อย่างน้อย 1 คน", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Update_RemovingSuperAdminRoleFromLastSuperAdmin_Returns409()
    {
        var super = await AddRoleAsync("super", isSuperAdmin: true);
        var id = await CreateAndGetIdAsync("boss@test.local", roleIds: [super.Id]);

        var response = await Client.PutAsJsonAsync($"/api/users/{id}",
            new { name = "Boss", email = "boss@test.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = true, roleIds = Array.Empty<Guid>() });

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "LAST_SUPER_ADMIN");
    }

    [Fact]
    public async Task Update_DisablingSuperAdmin_WhenAnotherExists_IsAllowed()
    {
        var super = await AddRoleAsync("super", isSuperAdmin: true);
        await CreateAndGetIdAsync("other-boss@test.local", roleIds: [super.Id]);
        var id = await CreateAndGetIdAsync("boss@test.local", roleIds: [super.Id]);

        var response = await Client.PutAsJsonAsync($"/api/users/{id}",
            new { name = "Boss", email = "boss@test.local", phone = Phone, departmentId = await DepartmentIdAsync(), isActive = false, roleIds = new[] { super.Id } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ===== DELETE /users/{id} =====

    [Fact]
    public async Task Delete_SoftDeletesUser()
    {
        var role = await AddRoleAsync("sales");
        var id = await CreateAndGetIdAsync("bye@test.local", "Bye", [role.Id]);

        var response = await Client.DeleteAsync($"/api/users/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("ลบผู้ใช้สำเร็จ", body.GetProperty("message").GetString());

        // data = ข้อมูลของผู้ใช้ที่ถูกลบ พร้อม role
        var data = body.GetProperty("data");
        Assert.Equal(id, data.GetProperty("id").GetGuid());
        Assert.Equal("bye@test.local", data.GetProperty("email").GetString());
        Assert.Equal("sales", data.GetProperty("roles")[0].GetProperty("code").GetString());

        var deletedAt = await WithDbAsync(db => db.Users.IgnoreQueryFilters()
            .Where(u => u.Id == id).Select(u => u.DeletedAt).SingleAsync());
        Assert.NotNull(deletedAt);

        await AssertErrorAsync(await Client.GetAsync($"/api/users/{id}"), HttpStatusCode.NotFound, "NOT_FOUND");
        await AssertErrorAsync(await Client.DeleteAsync($"/api/users/{id}"), HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task Delete_LastSuperAdmin_Returns409()
    {
        var super = await AddRoleAsync("super", isSuperAdmin: true);
        var id = await CreateAndGetIdAsync("boss@test.local", roleIds: [super.Id]);

        await AssertErrorAsync(await Client.DeleteAsync($"/api/users/{id}"), HttpStatusCode.Conflict, "LAST_SUPER_ADMIN");
    }

    [Fact]
    public async Task Delete_SystemUser_Returns404()
    {
        await SeedAsync();
        var systemId = await WithDbAsync(db => db.Users.Select(u => u.Id).SingleAsync());

        await AssertErrorAsync(await Client.DeleteAsync($"/api/users/{systemId}"), HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task DeletedUser_NoLongerBlocksRoleDelete()
    {
        var role = await AddRoleAsync("sales");
        var id = await CreateAndGetIdAsync("holder@test.local", roleIds: [role.Id]);
        await AssertErrorAsync(await Client.DeleteAsync($"/api/roles/{role.Id}"), HttpStatusCode.Conflict, "IN_USE");

        await Client.DeleteAsync($"/api/users/{id}");

        Assert.Equal(HttpStatusCode.OK, (await Client.DeleteAsync($"/api/roles/{role.Id}")).StatusCode);
    }

    // ===== ตัวช่วย =====

    private const string Phone = "0812345678";

    private async Task<HttpResponseMessage> CreateAsync(string name, string email, Guid[] roleIds) =>
        await Client.PostAsJsonAsync("/api/users",
            new { name, email, password = Password, phone = Phone, departmentId = await DepartmentIdAsync(), roleIds });

    private async Task<Guid> CreateAndGetIdAsync(string email, string name = "Test", Guid[]? roleIds = null)
    {
        var response = await CreateAsync(name, email, roleIds ?? []);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await ReadJsonAsync(response)).GetProperty("data").GetProperty("id").GetGuid();
    }

    private async Task<string[]> NamesAsync(string url) =>
        (await ReadJsonAsync(await Client.GetAsync(url))).GetProperty("data").EnumerateArray()
            .Select(u => u.GetProperty("name").GetString()!).ToArray();

    private async Task SeedAsync()
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }

    private static async Task<JsonElement> AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
        return body;
    }
}
