using galaxy_api.Entities;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Data.Seed;

// ใส่ข้อมูลตั้งต้นเฉพาะแถวที่ยังไม่มี รันซ้ำได้ไม่ซ้ำ
// รันด้วย: dotnet run -- seed (หลัง dotnet ef database update)
public class DatabaseSeeder(AppDbContext db, ILogger<DatabaseSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct = default)
    {
        var systemUser = await SeedSystemUserAsync(ct);
        await SeedSuperAdminRoleAsync(systemUser.Id, ct);
        await SeedPermissionsAsync(ct);
    }

    private async Task<User> SeedSystemUserAsync(CancellationToken ct)
    {
        // รวมแถวที่ถูกลบด้วย เพื่อไม่สร้างซ้ำ
        var existing = await db.Users.IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Email == SeedData.SystemUserEmail, ct);

        if (existing is not null)
        {
            logger.LogInformation("Seed: system user already exists ({Id})", existing.Id);
            return existing;
        }

        var user = new User
        {
            Name = SeedData.SystemUserName,
            Email = SeedData.SystemUserEmail,
            PasswordHash = "!",   // ไม่ใช่ hash ที่ถูกต้อง จึงตรวจรหัสผ่านผ่านไม่ได้
            IsActive = false      // ปิดบัญชีไว้ ล็อกอินไม่ได้
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Seed: created system user ({Id})", user.Id);
        return user;
    }

    private async Task SeedSuperAdminRoleAsync(Guid systemUserId, CancellationToken ct)
    {
        var exists = await db.Roles.AnyAsync(x => x.Code == SeedData.SuperAdminRoleCode, ct);
        if (exists)
        {
            logger.LogInformation("Seed: role {Code} already exists", SeedData.SuperAdminRoleCode);
            return;
        }

        db.Roles.Add(new Role
        {
            Code = SeedData.SuperAdminRoleCode,
            NameTh = SeedData.SuperAdminRoleNameTh,
            NameEn = SeedData.SuperAdminRoleNameEn,
            IsSuperAdmin = true,   // ข้ามการตรวจสิทธิ์ทั้งหมด
            IsSystem = true,       // แก้ไขหรือลบผ่าน API ไม่ได้
            CreatedBy = systemUserId,
            UpdatedBy = systemUserId
        });
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Seed: created role {Code}", SeedData.SuperAdminRoleCode);
    }

    private async Task SeedPermissionsAsync(CancellationToken ct)
    {
        var existing = await db.Permissions.Select(x => x.Code).ToListAsync(ct);

        var missing = SeedData.Permissions
            .Where(p => !existing.Contains(p.Code))
            .Select(p => new Permission
            {
                Code = p.Code,
                NameTh = p.NameTh,
                NameEn = p.NameEn,
                Module = p.Code.Split(':')[0]
            })
            .ToList();

        if (missing.Count == 0)
        {
            logger.LogInformation("Seed: all {Count} permissions already exist", SeedData.Permissions.Length);
            return;
        }

        db.Permissions.AddRange(missing);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Seed: created permissions {Codes}", string.Join(", ", missing.Select(x => x.Code)));
    }
}
