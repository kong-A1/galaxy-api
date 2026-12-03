using System.Net;
using System.Net.Http.Json;
using galaxy_api.Tests.Infrastructure;

namespace galaxy_api.Tests;

// phone และ departmentId ของผู้ใช้: บังคับตอนสร้างและแก้ (ฐาน galaxy_test)
public class UserPhoneTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task PhoneAndDepartment_AreSaved_Returned_AndCanBeChanged()
    {
        var departmentId = await DepartmentIdAsync();
        var created = await Client.PostAsJsonAsync("/api/users",
            new { name = "Test", email = "p@test.local", password = "Passw0rd!", phone = "+66812345678", departmentId, roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var user = (await ReadJsonAsync(created)).GetProperty("data");
        var id = user.GetProperty("id").GetGuid();
        Assert.Equal("+66812345678", user.GetProperty("phone").GetString());
        Assert.Equal("test_dept", user.GetProperty("department").GetProperty("code").GetString());

        var list = (await ReadJsonAsync(await Client.GetAsync("/api/users"))).GetProperty("data");
        Assert.Equal("test_dept", list[0].GetProperty("department").GetProperty("code").GetString());

        var changed = await Client.PutAsJsonAsync($"/api/users/{id}",
            new { name = "Test", email = "p@test.local", phone = "0812345678", departmentId, isActive = true, roleIds = Array.Empty<Guid>() });
        Assert.Equal("0812345678", (await ReadJsonAsync(changed)).GetProperty("data").GetProperty("phone").GetString());
    }

    [Theory]
    [InlineData("081-234-5678")]
    [InlineData("12345678")]            // สั้นกว่า 9 หลัก
    [InlineData("1234567890123456")]    // ยาวกว่า 15 หลัก
    [InlineData("abcdefghij")]
    [InlineData("")]
    public async Task InvalidPhone_Returns400(string phone)
    {
        var response = await Client.PostAsJsonAsync("/api/users",
            new { name = "Test", email = "p@test.local", password = "Passw0rd!", phone, departmentId = await DepartmentIdAsync(), roleIds = Array.Empty<Guid>() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("phone", out _));
    }

    [Fact]
    public async Task MissingOrUnknownDepartment_Returns400()
    {
        var missing = await Client.PostAsJsonAsync("/api/users",
            new { name = "Test", email = "p@test.local", password = "Passw0rd!", phone = "0812345678", roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.True((await ReadJsonAsync(missing)).GetProperty("errors").TryGetProperty("departmentId", out _));

        var unknown = Guid.NewGuid();
        var response = await Client.PostAsJsonAsync("/api/users",
            new { name = "Test", email = "p@test.local", password = "Passw0rd!", phone = "0812345678", departmentId = unknown, roleIds = Array.Empty<Guid>() });
        var errors = (await ReadJsonAsync(response)).GetProperty("errors");
        Assert.Equal($"ไม่พบแผนก: {unknown}", errors.GetProperty("departmentId")[0].GetString());
    }
}
