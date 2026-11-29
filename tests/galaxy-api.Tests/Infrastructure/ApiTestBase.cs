using System.Net.Http.Json;
using System.Text.Json;
using galaxy_api.Data;
using galaxy_api.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace galaxy_api.Tests.Infrastructure;

// พื้นฐานของ test ที่ยิง API: ล้างฐานก่อนทุก test และมีตัวช่วยเตรียมข้อมูล
[Collection("api")]
public abstract class ApiTestBase(ApiFactory factory) : IAsyncLifetime
{
    // ไม่ส่ง Accept-Language = ภาษาไทย
    protected HttpClient Client { get; } = factory.CreateClient();

    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    // ใช้ DbContext ของแอปเพื่อเตรียมหรือตรวจข้อมูล
    protected async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await action(db);
    }

    protected Task<Role> AddRoleAsync(
        string code,
        string? nameTh = null,
        string? nameEn = null,
        bool isActive = true,
        bool isSuperAdmin = false,
        bool isSystem = false) =>
        WithDbAsync(async db =>
        {
            var role = new Role
            {
                Code = code,
                NameTh = nameTh ?? code,
                NameEn = nameEn,
                IsActive = isActive,
                IsSuperAdmin = isSuperAdmin,
                IsSystem = isSystem
            };
            db.Roles.Add(role);
            await db.SaveChangesAsync();
            return role;
        });

    // เพิ่มผู้ใช้ที่ถือ role นี้ (softDeleted = ผู้ใช้ถูกลบแล้ว)
    protected Task<User> AddUserWithRoleAsync(Guid roleId, bool softDeleted = false) =>
        WithDbAsync(async db =>
        {
            var user = new User
            {
                Name = "Test User",
                Email = $"{Guid.NewGuid():N}@test.local",
                PasswordHash = "not-a-real-hash"
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = roleId });
            await db.SaveChangesAsync();

            if (softDeleted)
            {
                db.Users.Remove(user); // AuditInterceptor เปลี่ยนเป็น soft delete
                await db.SaveChangesAsync();
            }

            return user;
        });
}
