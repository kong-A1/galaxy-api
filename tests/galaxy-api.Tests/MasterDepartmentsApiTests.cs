using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Data.Seed;
using galaxy_api.Entities;
using galaxy_api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace galaxy_api.Tests;

// /api/master-departments (ฐาน galaxy_test)
public class MasterDepartmentsApiTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task CreateGetUpdateListDelete()
    {
        var created = await Client.PostAsJsonAsync("/api/master-departments", new { code = "legal", nameTh = " กฎหมาย ", nameEn = "Legal" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var data = (await ReadJsonAsync(created)).GetProperty("data");
        var id = data.GetProperty("id").GetGuid();
        Assert.Equal("กฎหมาย", data.GetProperty("nameTh").GetString());
        Assert.True(data.GetProperty("isActive").GetBoolean());

        var updated = await Client.PutAsJsonAsync($"/api/master-departments/{id}", new { nameTh = "ฝ่ายกฎหมาย", isActive = false });
        data = (await ReadJsonAsync(updated)).GetProperty("data");
        Assert.Equal("legal", data.GetProperty("code").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("nameEn").ValueKind);
        Assert.False(data.GetProperty("isActive").GetBoolean());

        var list = await ReadJsonAsync(await Client.GetAsync("/api/master-departments?q=กฎหมาย&isActive=false"));
        Assert.Equal(1, list.GetProperty("meta").GetProperty("total").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await Client.DeleteAsync($"/api/master-departments/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/api/master-departments/{id}")).StatusCode);
    }

    [Fact]
    public async Task DuplicateCode_Returns409_AndInvalidCode_Returns400()
    {
        await Client.PostAsJsonAsync("/api/master-departments", new { code = "legal", nameTh = "กฎหมาย" });

        var duplicate = await Client.PostAsJsonAsync("/api/master-departments", new { code = "legal", nameTh = "ซ้ำ" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("ALREADY_EXISTS", (await ReadJsonAsync(duplicate)).GetProperty("code").GetString());

        var invalid = await Client.PostAsJsonAsync("/api/master-departments", new { code = "Bad Code", nameTh = "" });
        var errors = (await ReadJsonAsync(invalid)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("code", out _));
        Assert.True(errors.TryGetProperty("nameTh", out _));
    }

    [Fact]
    public async Task DeleteDepartmentWithUsers_Returns409_UntilTheUserIsDeleted()
    {
        var departmentId = await DepartmentIdAsync();
        var userId = await WithDbAsync(async db =>
        {
            var user = new User { Name = "Test", Email = "d@test.local", PasswordHash = "x", DepartmentId = departmentId };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return user.Id;
        });

        var blocked = await Client.DeleteAsync($"/api/master-departments/{departmentId}");
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("IN_USE", (await ReadJsonAsync(blocked)).GetProperty("code").GetString());

        await Client.DeleteAsync($"/api/users/{userId}");
        Assert.Equal(HttpStatusCode.OK, (await Client.DeleteAsync($"/api/master-departments/{departmentId}")).StatusCode);
    }

    [Fact]
    public async Task Seed_CreatesFourDepartments_AndDoesNotRestoreADeletedOne()
    {
        await SeedAsync();
        Assert.Equal(
            ["customer_service", "it", "marketing", "sales"],
            await WithDbAsync(db => db.MasterDepartments.OrderBy(d => d.Code).Select(d => d.Code).ToListAsync()));

        await WithDbAsync(async db =>
        {
            db.MasterDepartments.Remove(await db.MasterDepartments.SingleAsync(d => d.Code == "it"));
            return await db.SaveChangesAsync();
        });
        await SeedAsync();

        Assert.Equal(3, await WithDbAsync(db => db.MasterDepartments.CountAsync()));
    }

    [Fact]
    public async Task List_NewestFirst_AndByCodeWhenCreatedTogether()
    {
        await SeedAsync();   // 4 แผนกสร้างพร้อมกัน
        await Client.PostAsJsonAsync("/api/master-departments", new { code = "zzz_new", nameTh = "ใหม่" });

        var data = (await ReadJsonAsync(await Client.GetAsync("/api/master-departments"))).GetProperty("data");

        Assert.Equal(
            ["zzz_new", "customer_service", "it", "marketing", "sales"],
            data.EnumerateArray().Select(d => d.GetProperty("code").GetString()!));
    }

    private async Task SeedAsync()
    {
        using var scope = Factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }
}
