using System.ComponentModel.DataAnnotations;
using galaxy_api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Data.Seed;

// ใส่ข้อมูลตั้งต้นเฉพาะแถวที่ยังไม่มี รันซ้ำได้ไม่ซ้ำ
// รันด้วย: dotnet run -- seed (หลัง dotnet ef database update)
public class DatabaseSeeder(
    AppDbContext db,
    IPasswordHasher<User> passwordHasher,
    IConfiguration configuration,
    ILogger<DatabaseSeeder> logger)
{
    // menus: ไม่ส่ง = SeedData.Menus (test ส่งรายการของตัวเอง)
    public async Task SeedAsync(IReadOnlyList<SeedMenu>? menus = null, CancellationToken ct = default)
    {
        var systemUser = await SeedSystemUserAsync(ct);
        await SeedSuperAdminRoleAsync(systemUser.Id, ct);
        await SeedPermissionsAsync(ct);
        await SeedSuperAdminPermissionsAsync(systemUser.Id, ct);
        await SeedDepartmentsAsync(systemUser.Id, ct);
        await SeedMenusAsync(menus ?? SeedData.Menus, systemUser.Id, ct);
        await SeedFirstAdminAsync(systemUser.Id, ct);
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
            Icon = SeedData.SuperAdminRoleIcon,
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

    // ผูกสิทธิ์ทุกตัวให้ role superadmin (เพิ่มเฉพาะคู่ที่ยังไม่มี)
    // superadmin ผ่านการตรวจสิทธิ์อยู่แล้ว แถวเหล่านี้ให้ข้อมูลของ role ตรงกับความเป็นจริงเมื่อเปิดดู
    private async Task SeedSuperAdminPermissionsAsync(Guid systemUserId, CancellationToken ct)
    {
        var role = await db.Roles.SingleOrDefaultAsync(
            x => x.Code == SeedData.SuperAdminRoleCode && x.IsSuperAdmin, ct);
        if (role is null) return;

        var missing = await db.Permissions
            .Where(p => !db.PermissionRoles.Any(pr => pr.RoleId == role.Id && pr.PermissionId == p.Id))
            .Select(p => p.Id)
            .ToListAsync(ct);

        if (missing.Count == 0) return;

        db.PermissionRoles.AddRange(missing.Select(id =>
            new PermissionRole { RoleId = role.Id, PermissionId = id }));
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Seed: linked {Count} permissions to role {Code}", missing.Count, role.Code);
    }

    // เพิ่มเฉพาะแผนกที่ยังไม่เคยมี (รวมที่ถูกลบ เพื่อไม่สร้างคืน) แผนกที่มีอยู่ไม่ถูกแก้
    private async Task SeedDepartmentsAsync(Guid systemUserId, CancellationToken ct)
    {
        var existing = await db.MasterDepartments.IgnoreQueryFilters().Select(x => x.Code).ToListAsync(ct);
        var missing = SeedData.Departments
            .Where(d => !existing.Contains(d.Code))
            .Select(d => new MasterDepartment
            {
                Code = d.Code,
                NameTh = d.NameTh,
                NameEn = d.NameEn,
                CreatedBy = systemUserId,
                UpdatedBy = systemUserId
            })
            .ToList();

        if (missing.Count == 0) return;

        db.MasterDepartments.AddRange(missing);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Seed: created departments {Codes}", string.Join(", ", missing.Select(x => x.Code)));
    }

    // เพิ่มเฉพาะเมนูที่ยังไม่เคยมี (รวมที่ถูกลบ เพื่อไม่สร้างคืน) พร้อมสิทธิ์ที่ผูก เมนูที่มีอยู่ไม่ถูกแก้
    private async Task SeedMenusAsync(IReadOnlyList<SeedMenu> menus, Guid systemUserId, CancellationToken ct)
    {
        var existing = await db.MasterMenus.IgnoreQueryFilters().AsNoTracking().ToListAsync(ct);
        var knownCodes = existing.Select(x => x.Code).ToHashSet();
        var live = existing.Where(x => x.DeletedAt is null).ToList();
        var topLevelIds = live.Where(x => x.ParentId is null).ToDictionary(x => x.Code, x => x.Id);
        var usedRoutes = live.Select(x => x.Route).OfType<string>().ToHashSet();
        var permissionIds = await db.Permissions.ToDictionaryAsync(x => x.Code, x => x.Id, ct);

        // เมนูกับสิทธิ์ที่ผูกต้องสำเร็จพร้อมกัน ไม่เช่นนั้นรอบถัดไปจะข้ามเมนูที่ยังไม่มีสิทธิ์
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // ในรายการต้องเรียงเมนูแม่ไว้ก่อนเมนูย่อย
        foreach (var item in menus.Where(x => !knownCodes.Contains(x.Code)))
        {
            Guid? parentId = null;
            if (item.ParentCode is not null)
            {
                if (!topLevelIds.TryGetValue(item.ParentCode, out var id))
                {
                    logger.LogWarning("Seed: skipped menu {Code}, parent {Parent} is not a top-level menu",
                        item.Code, item.ParentCode);
                    continue;
                }
                parentId = id;
            }

            if (item.Route is not null && !usedRoutes.Add(item.Route))
            {
                logger.LogWarning("Seed: skipped menu {Code}, route {Route} is already used", item.Code, item.Route);
                continue;
            }

            var menu = new MasterMenu
            {
                ParentId = parentId,
                Code = item.Code,
                NameTh = item.NameTh,
                NameEn = item.NameEn,
                Route = item.Route,
                Icon = item.Icon,
                SortOrder = item.SortOrder,
                CreatedBy = systemUserId,
                UpdatedBy = systemUserId
            };
            db.MasterMenus.Add(menu);
            await db.SaveChangesAsync(ct);   // ได้ id จากฐาน

            db.MenuPermissions.AddRange(item.PermissionCodes
                .Select(code => new MenuPermission { MenuId = menu.Id, PermissionId = permissionIds[code] }));
            await db.SaveChangesAsync(ct);

            if (parentId is null) topLevelIds[menu.Code] = menu.Id;
            logger.LogInformation("Seed: created menu {Code}", menu.Code);
        }

        await tx.CommitAsync(ct);
    }

    // ผู้ดูแลสูงสุดคนแรก อ่านจาก Seed:AdminEmail / AdminPassword / AdminName
    // (user secrets หรือ environment variable) ห้าม log รหัสผ่าน
    private async Task SeedFirstAdminAsync(Guid systemUserId, CancellationToken ct)
    {
        var email = configuration["Seed:AdminEmail"]?.Trim();
        var password = configuration["Seed:AdminPassword"];

        if (string.IsNullOrEmpty(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Seed: skipped first admin, Seed:AdminEmail and Seed:AdminPassword are not both set");
            return;
        }

        var hasAdmin = await db.Users.AnyAsync(u =>
            u.Email != SeedData.SystemUserEmail && u.IsActive && db.UserRoles.Any(ur =>
                ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.IsSuperAdmin && r.IsActive)), ct);
        if (hasAdmin)
        {
            logger.LogInformation("Seed: skipped first admin, an active super admin already exists");
            return;
        }

        var lower = email.ToLowerInvariant();
        if (await db.Users.IgnoreQueryFilters().AnyAsync(x => x.Email.ToLower() == lower, ct))
        {
            logger.LogWarning("Seed: skipped first admin, the email is already used by another or a deleted user");
            return;
        }

        var role = await db.Roles.SingleOrDefaultAsync(
            x => x.Code == SeedData.SuperAdminRoleCode && x.IsSuperAdmin && x.IsActive, ct);
        if (role is null)
        {
            logger.LogWarning("Seed: skipped first admin, role {Code} is not an active super admin role",
                SeedData.SuperAdminRoleCode);
            return;
        }

        // กติกาเดียวกับ CreateUserRequest
        if (email.Length > 255 || !new EmailAddressAttribute().IsValid(email))
        {
            throw new InvalidOperationException("Seed:AdminEmail must be a valid email of at most 255 characters.");
        }

        if (password.Length is < 8 or > 128)
        {
            throw new InvalidOperationException("Seed:AdminPassword must be 8 to 128 characters.");
        }

        var user = new User
        {
            Name = configuration["Seed:AdminName"]?.Trim() is { Length: > 0 } name ? name : "Administrator",
            Email = email,
            PasswordHash = "",
            MustChangePassword = true,
            CreatedBy = systemUserId,
            UpdatedBy = systemUserId
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id, CreatedBy = systemUserId });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        logger.LogInformation("Seed: created first admin ({Id})", user.Id);
    }
}
