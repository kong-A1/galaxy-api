using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Tests;

// ยิง Role API ผ่าน HTTP กับฐาน galaxy_test (ข้อมูลถูกล้างก่อนทุก test)
public class RolesApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    private static readonly Guid UnknownId = Guid.Empty;

    // ===== GET /roles =====

    [Fact]
    public async Task List_WhenEmpty_ReturnsEmptyDataAndMeta()
    {
        var response = await Client.GetAsync("/api/roles");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(200, body.GetProperty("status").GetInt32());
        Assert.Equal("สำเร็จ", body.GetProperty("message").GetString());
        Assert.Equal(0, body.GetProperty("data").GetArrayLength());
        Assert.Equal(1, body.GetProperty("meta").GetProperty("page").GetInt32());
        Assert.Equal(10, body.GetProperty("meta").GetProperty("pageSize").GetInt32());
        Assert.Equal(0, body.GetProperty("meta").GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task List_PagesNewestFirst_AndTotalCountsAll()
    {
        foreach (var code in new[] { "c_role", "a_role", "b_role" })
        {
            await AddRoleAsync(code);
        }

        Assert.Equal(["b_role", "a_role"], Codes(await ReadJsonAsync(await Client.GetAsync("/api/roles?pageSize=2"))));

        var body = await ReadJsonAsync(await Client.GetAsync("/api/roles?page=2&pageSize=2"));

        Assert.Equal(["c_role"], Codes(body));
        Assert.Equal(3, body.GetProperty("meta").GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("q=admin", new[] { "superadmin", "admin" })]
    [InlineData("q=ADMIN", new[] { "superadmin", "admin" })]
    [InlineData("q=ผู้ดูแล", new[] { "superadmin", "admin" })]
    [InlineData("q=Staff", new[] { "staff" })]
    [InlineData("q=%20%20staff%20%20", new[] { "staff" })]
    [InlineData("q=_", new[] { "sales_team" })]
    [InlineData("q=%25", new string[0])]
    [InlineData("isActive=false", new[] { "staff" })]
    [InlineData("q=admin&isActive=true", new[] { "superadmin", "admin" })]
    public async Task List_SearchAndFilter(string query, string[] expected)
    {
        await AddRoleAsync("admin", "ผู้ดูแลระบบ", "Admin");
        await AddRoleAsync("superadmin", "ผู้ดูแลระบบสูงสุด", "Super Admin");
        await AddRoleAsync("staff", "พนักงาน", "Staff", isActive: false);
        await AddRoleAsync("sales_team", "ทีมขาย");

        var body = await ReadJsonAsync(await Client.GetAsync($"/api/roles?{query}"));

        Assert.Equal(expected, Codes(body));
        Assert.Equal(expected.Length, body.GetProperty("meta").GetProperty("total").GetInt32());
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=101", "pageSize")]
    [InlineData("page=abc", "page")]
    [InlineData("isActive=abc", "isActive")]
    public async Task List_InvalidQuery_Returns400(string query, string field)
    {
        var response = await Client.GetAsync($"/api/roles?{query}");

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.True(body.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task List_SearchTooLong_Returns400()
    {
        var response = await Client.GetAsync($"/api/roles?q={new string('a', 51)}");

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal("คำค้นหาต้องไม่เกิน 50 ตัวอักษร", body.GetProperty("errors").GetProperty("q")[0].GetString());
    }

    // ===== POST /roles =====

    [Fact]
    public async Task Create_ReturnsCreatedRole_TrimsNames_BlankEnglishIsNull()
    {
        var response = await Client.PostAsJsonAsync("/api/roles",
            new { code = "sales", nameTh = "  ฝ่ายขาย  ", nameEn = "   " });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(201, body.GetProperty("status").GetInt32());
        Assert.Equal("สร้างบทบาทสำเร็จ", body.GetProperty("message").GetString());

        var data = body.GetProperty("data");
        Assert.Equal("sales", data.GetProperty("code").GetString());
        Assert.Equal("ฝ่ายขาย", data.GetProperty("nameTh").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("nameEn").ValueKind);
        Assert.True(data.GetProperty("isActive").GetBoolean());
        Assert.False(data.GetProperty("isSuperAdmin").GetBoolean());
        Assert.False(data.GetProperty("isSystem").GetBoolean());
    }

    [Fact]
    public async Task Create_IgnoresSuperAdminAndSystemFromRequest()
    {
        var response = await Client.PostAsJsonAsync("/api/roles",
            new { code = "sneaky", nameTh = "ลองตั้งเอง", isSuperAdmin = true, isSystem = true });

        var data = (await ReadJsonAsync(response)).GetProperty("data");
        Assert.False(data.GetProperty("isSuperAdmin").GetBoolean());
        Assert.False(data.GetProperty("isSystem").GetBoolean());
    }

    [Fact]
    public async Task Create_DuplicateCode_Returns409()
    {
        await AddRoleAsync("sales");

        var response = await Client.PostAsJsonAsync("/api/roles", new { code = "sales", nameTh = "ซ้ำ" });

        var body = await AssertErrorAsync(response, HttpStatusCode.Conflict, "ALREADY_EXISTS");
        Assert.Equal("บทบาทนี้มีอยู่แล้ว", body.GetProperty("message").GetString());
        Assert.Equal("ค่าที่ซ้ำ: sales", body.GetProperty("description").GetString());
    }

    [Fact]
    public async Task Create_CodeOfSoftDeletedRole_CanBeReused()
    {
        var role = await AddRoleAsync("old_role");
        await Client.DeleteAsync($"/api/roles/{role.Id}");

        var response = await Client.PostAsJsonAsync("/api/roles", new { code = "old_role", nameTh = "ใช้รหัสเดิม" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"code":"Bad-Code","nameTh":"x"}""", "code", "รหัสใช้ได้เฉพาะ a-z, 0-9 และ _")]
    [InlineData("""{"code":"ok"}""", "nameTh", "กรุณากรอกชื่อภาษาไทย")]
    [InlineData("""{"code":"aaaaaaaaaaaaaaaaaaaaa","nameTh":"x"}""", "code", "รหัสต้องไม่เกิน 20 ตัวอักษร")]
    [InlineData("""{bad""", "$", "รูปแบบข้อมูลไม่ถูกต้อง")]
    public async Task Create_InvalidBody_Returns400(string json, string field, string message)
    {
        var response = await Client.PostAsync("/api/roles", Json(json));

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Contains(message, Messages(body, field));
    }

    [Fact]
    public async Task Create_InEnglish_ReturnsEnglishMessages()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/roles") { Content = Json("""{"code":"ok"}""") };
        request.Headers.Add("Accept-Language", "en");

        var body = await AssertErrorAsync(await Client.SendAsync(request), HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Equal("Please check the submitted data", body.GetProperty("message").GetString());
        Assert.Contains("Thai name is required", Messages(body, "nameTh"));
    }

    // ===== POST /roles/batch =====

    [Fact]
    public async Task Batch_CreatesAll()
    {
        var response = await Client.PostAsJsonAsync("/api/roles/batch", new
        {
            roles = new[] { new { code = "a_role", nameTh = "เอ" }, new { code = "b_role", nameTh = "บี" } }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, (await ReadJsonAsync(response)).GetProperty("data").GetArrayLength());
    }

    [Fact]
    public async Task Batch_WithOneDuplicate_SavesNothing()
    {
        await AddRoleAsync("existing");

        var response = await Client.PostAsJsonAsync("/api/roles/batch", new
        {
            roles = new[] { new { code = "existing", nameTh = "ซ้ำ" }, new { code = "brand_new", nameTh = "ใหม่" } }
        });

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "ALREADY_EXISTS");
        var saved = await WithDbAsync(db => db.Roles.AnyAsync(r => r.Code == "brand_new"));
        Assert.False(saved);
    }

    [Theory]
    [InlineData("""{"roles":[]}""", "รายการบทบาทต้องมีอย่างน้อย 1 รายการ")]
    [InlineData("""{"roles":[null]}""", "รายการบทบาทมีรายการที่ว่าง")]
    [InlineData("""{"roles":[{"code":"same","nameTh":"ก"},{"code":"same","nameTh":"ข"}]}""", "ค่าที่ซ้ำ: same")]
    public async Task Batch_InvalidBody_Returns400(string json, string message)
    {
        var response = await Client.PostAsync("/api/roles/batch", Json(json));

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Contains(message, Messages(body, "roles"));
    }

    // ===== GET /roles/{id} =====

    [Fact]
    public async Task GetById_ReturnsRole()
    {
        var role = await AddRoleAsync("admin", "ผู้ดูแลระบบ", "Admin");

        var response = await Client.GetAsync($"/api/roles/{role.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await ReadJsonAsync(response)).GetProperty("data");
        Assert.Equal(role.Id, data.GetProperty("id").GetGuid());
        Assert.Equal("ผู้ดูแลระบบ", data.GetProperty("nameTh").GetString());
    }

    [Fact]
    public async Task GetById_Unknown_Returns404()
    {
        var body = await AssertErrorAsync(
            await Client.GetAsync($"/api/roles/{UnknownId}"), HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.Equal("ไม่พบบทบาท", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task GetById_InEnglish_ReturnsEnglishMessage()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/roles/{UnknownId}");
        request.Headers.Add("Accept-Language", "en");

        var body = await AssertErrorAsync(await Client.SendAsync(request), HttpStatusCode.NotFound, "NOT_FOUND");
        Assert.Equal("Role not found", body.GetProperty("message").GetString());
    }

    // ===== PUT /roles/{id} =====

    [Fact]
    public async Task Update_ChangesNamesAndStatus()
    {
        var role = await AddRoleAsync("sales", "ฝ่ายขาย", "Sales");

        var response = await Client.PutAsJsonAsync($"/api/roles/{role.Id}",
            new { nameTh = "  ฝ่ายขายใหม่  ", isActive = false });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("แก้ไขบทบาทสำเร็จ", body.GetProperty("message").GetString());
        var data = body.GetProperty("data");
        Assert.Equal("ฝ่ายขายใหม่", data.GetProperty("nameTh").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("nameEn").ValueKind); // ไม่ส่ง = ล้างชื่ออังกฤษ
        Assert.False(data.GetProperty("isActive").GetBoolean());
        Assert.Equal("sales", data.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Update_WithoutIsActive_Returns400()
    {
        var role = await AddRoleAsync("sales");

        var response = await Client.PutAsJsonAsync($"/api/roles/{role.Id}", new { nameTh = "ฝ่ายขาย" });

        var body = await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_FAILED");
        Assert.Contains("กรุณากรอกสถานะการใช้งาน", Messages(body, "isActive"));
    }

    [Fact]
    public async Task Update_Unknown_Returns404() =>
        await AssertErrorAsync(
            await Client.PutAsJsonAsync($"/api/roles/{UnknownId}", new { nameTh = "x", isActive = true }),
            HttpStatusCode.NotFound, "NOT_FOUND");

    [Fact]
    public async Task Update_SystemRole_Returns409()
    {
        var role = await AddRoleAsync("system_role", isSystem: true);

        var response = await Client.PutAsJsonAsync($"/api/roles/{role.Id}", new { nameTh = "x", isActive = true });

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "SYSTEM_PROTECTED");
    }

    [Fact]
    public async Task Update_DisableSuperAdmin_Returns409()
    {
        var role = await AddRoleAsync("super", isSuperAdmin: true);

        var response = await Client.PutAsJsonAsync($"/api/roles/{role.Id}", new { nameTh = "x", isActive = false });

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "SUPER_ADMIN_PROTECTED");
    }

    [Fact]
    public async Task Update_SuperAdminName_IsAllowed()
    {
        var role = await AddRoleAsync("super", isSuperAdmin: true);

        var response = await Client.PutAsJsonAsync($"/api/roles/{role.Id}", new { nameTh = "ชื่อใหม่", isActive = true });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ===== DELETE /roles/{id} =====

    [Fact]
    public async Task Delete_SoftDeletesRole()
    {
        var role = await AddRoleAsync("sales");

        var response = await Client.DeleteAsync($"/api/roles/{role.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("ลบบทบาทสำเร็จ", body.GetProperty("message").GetString());
        // data = ข้อมูลของ role ที่ถูกลบ
        Assert.Equal(role.Id, body.GetProperty("data").GetProperty("id").GetGuid());
        Assert.Equal("sales", body.GetProperty("data").GetProperty("code").GetString());

        // แถวยังอยู่ แต่มี deleted_at
        var deletedAt = await WithDbAsync(db => db.Roles.IgnoreQueryFilters()
            .Where(r => r.Id == role.Id).Select(r => r.DeletedAt).SingleAsync());
        Assert.NotNull(deletedAt);

        await AssertErrorAsync(await Client.GetAsync($"/api/roles/{role.Id}"), HttpStatusCode.NotFound, "NOT_FOUND");
        await AssertErrorAsync(await Client.DeleteAsync($"/api/roles/{role.Id}"), HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task Delete_SystemRole_Returns409()
    {
        var role = await AddRoleAsync("system_role", isSystem: true);

        await AssertErrorAsync(await Client.DeleteAsync($"/api/roles/{role.Id}"), HttpStatusCode.Conflict, "SYSTEM_PROTECTED");
    }

    [Fact]
    public async Task Delete_SuperAdminRole_Returns409()
    {
        var role = await AddRoleAsync("super", isSuperAdmin: true);

        await AssertErrorAsync(await Client.DeleteAsync($"/api/roles/{role.Id}"), HttpStatusCode.Conflict, "SUPER_ADMIN_PROTECTED");
    }

    [Fact]
    public async Task Delete_RoleWithUser_Returns409()
    {
        var role = await AddRoleAsync("sales");
        await AddUserWithRoleAsync(role.Id);

        var body = await AssertErrorAsync(await Client.DeleteAsync($"/api/roles/{role.Id}"), HttpStatusCode.Conflict, "IN_USE");
        Assert.Equal("ลบบทบาทไม่ได้ เพราะยังมีการใช้งานอยู่", body.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Delete_RoleWhoseOnlyUserIsSoftDeleted_IsAllowed()
    {
        var role = await AddRoleAsync("sales");
        await AddUserWithRoleAsync(role.Id, softDeleted: true);

        Assert.Equal(HttpStatusCode.OK, (await Client.DeleteAsync($"/api/roles/{role.Id}")).StatusCode);
    }

    // ===== error ที่ระบบตอบเอง =====

    [Theory]
    [InlineData("/nope")]
    [InlineData("/api/roles/not-a-guid")]
    public async Task UnknownUrl_Returns404WithBody(string url) =>
        await AssertErrorAsync(await Client.GetAsync(url), HttpStatusCode.NotFound, "NOT_FOUND");

    [Fact]
    public async Task WrongMethod_Returns405() =>
        await AssertErrorAsync(
            await Client.SendAsync(new HttpRequestMessage(HttpMethod.Patch, "/api/roles")),
            HttpStatusCode.MethodNotAllowed, "METHOD_NOT_ALLOWED");

    [Fact]
    public async Task WrongContentType_Returns415() =>
        await AssertErrorAsync(
            await Client.PostAsync("/api/roles", new StringContent("x")),
            HttpStatusCode.UnsupportedMediaType, "UNSUPPORTED_MEDIA_TYPE");

    // ===== ตัวช่วย =====

    // ตรวจ status, code และว่ามี traceId
    private static async Task<JsonElement> AssertErrorAsync(
        HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal((int)status, body.GetProperty("status").GetInt32());
        Assert.Equal(code, body.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("message").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
        return body;
    }

    private static string[] Codes(JsonElement body) =>
        body.GetProperty("data").EnumerateArray().Select(r => r.GetProperty("code").GetString()!).ToArray();

    private static string[] Messages(JsonElement body, string field) =>
        body.GetProperty("errors").GetProperty(field).EnumerateArray().Select(e => e.GetString()!).ToArray();

    private static StringContent Json(string json) => new(json, System.Text.Encoding.UTF8, "application/json");
}
