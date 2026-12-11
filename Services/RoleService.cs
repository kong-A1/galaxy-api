using galaxy_api.Data;
using galaxy_api.Interfaces;
using Microsoft.EntityFrameworkCore;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Responses;
using galaxy_api.Dtos.Requests;
using galaxy_api.Entities;
using galaxy_api.Extensions;
using galaxy_api.Resources;
using Npgsql;

namespace galaxy_api.Services;

public class RoleService(AppDbContext db) : IRoleService
{
    public async Task<PagedResult<RoleResponse>> GetRolesAsync(RoleListRequest request, CancellationToken ct)
    {
        var query = db.Roles.AsNoTracking();

        // คำค้นหา: อยู่ในส่วนใดก็ได้ของ code, nameTh, nameEn (ILIKE = ไม่สนตัวพิมพ์เล็กใหญ่)
        var q = request.Q.TrimToNull();
        if (q is not null)
        {
            var pattern = $"%{q.EscapeLike()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.Code, pattern, @"\") ||
                EF.Functions.ILike(x.NameTh, pattern, @"\") ||
                (x.NameEn != null && EF.Functions.ILike(x.NameEn, pattern, @"\")));
        }

        if (request.IsActive is bool isActive)
        {
            query = query.Where(x => x.IsActive == isActive);
        }

        // นับเฉพาะที่ตรงเงื่อนไข ก่อนแบ่งหน้า
        var total = await query.CountAsync(ct);

        var roles = await query
            // ที่สร้างล่าสุดขึ้นก่อน แถวที่สร้างพร้อมกัน (เช่นจาก seed) เรียงต่อด้วย code
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Code)
            .ThenBy(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        // นับผู้ใช้ของทุก role ในหน้านี้ด้วย query เดียว
        var counts = await CountUsersAsync(roles.Select(x => x.Id), ct);
        var items = roles.Select(x => ToResponse(x, counts.GetValueOrDefault(x.Id))).ToList();

        return new PagedResult<RoleResponse>(items, new PageMeta(request.Page, request.PageSize, total));
    }

    // ทีละรายการ: ใช้ขั้นตอนเดียวกับแบบหลายรายการ
    public async Task<ServiceResult<RoleResponse>> CreateRoleAsync(CreateRoleItem request, CancellationToken ct)
    {
        var result = await CreateRolesAsync(new CreateRolesRequest { Roles = [request] }, ct);

        return result.IsSuccess
            ? result.Data![0]
            : result.Failure!;
    }

    public async Task<ServiceResult<List<RoleResponse>>> CreateRolesAsync(CreateRolesRequest request, CancellationToken ct)
    {
        var roles = request.Roles
            .Select(x => new Role
            {
                Code = x.Code,
                NameTh = x.NameTh.Trim(),
                NameEn = x.NameEn.TrimToNull(),
                Icon = x.Icon.TrimToNull()
            })
            .ToList();

        db.Roles.AddRange(roles);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_roles_code"
        })
        {
            var codes = roles.Select(x => x.Code).ToList();

            var duplicates = await db.Roles
                .Where(x => codes.Contains(x.Code))
                .Select(x => x.Code)
                .ToListAsync(ct);

            return ErrorStatus.AlreadyExists.WithValues(duplicates);
        }

        return roles.Select(x => ToResponse(x, default)).ToList();
    }

    public async Task<ServiceResult<RoleDetailResponse>> GetRoleByIdAsync(Guid id, CancellationToken ct)
    {
        var role = await db.Roles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

        return role is null
            ? ErrorStatus.NotFound
            : await ToDetailAsync(role, ct);
    }

    // แทนที่ permission ของ role ทั้งชุด
    public async Task<ServiceResult<RoleDetailResponse>> SetPermissionsAsync(
        Guid id, RolePermissionsRequest request, CancellationToken ct)
    {
        var role = await FindRoleAsync(id, ct);
        if (role is null) return ErrorStatus.NotFound;
        if (role.IsSystem) return ErrorStatus.SystemProtected;

        var permissionIds = request.PermissionIds.Distinct().ToList();

        var found = await db.Permissions
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(ct);
        var missing = permissionIds.Except(found).ToList();
        if (missing.Count > 0)
        {
            return ServiceFailure.MissingReferences(
                nameof(RolePermissionsRequest.PermissionIds), MessageKeys.Permission, missing);
        }

        var current = await db.PermissionRoles.Where(pr => pr.RoleId == id).ToListAsync(ct);
        db.PermissionRoles.RemoveRange(current.Where(pr => !permissionIds.Contains(pr.PermissionId)));
        db.PermissionRoles.AddRange(permissionIds
            .Where(pid => current.All(pr => pr.PermissionId != pid))
            .Select(pid => new PermissionRole { RoleId = id, PermissionId = pid }));

        await db.SaveChangesAsync(ct);

        return await ToDetailAsync(role, ct);
    }

    public async Task<ServiceResult<RoleResponse>> UpdateRoleAsync(Guid id, UpdateRoleRequest request, CancellationToken ct)
    {
        // 1. หา role
        var role = await FindRoleAsync(id, ct);

        if (role is null)
        {
            return ErrorStatus.NotFound;
        }

        // 2. ตรวจกติกา
        if (role.IsSystem)
        {
            return ErrorStatus.SystemProtected;
        }

        var isActive = request.IsActive!.Value;

        if (role.IsSuperAdmin && !isActive)
        {
            return ErrorStatus.SuperAdminProtected;
        }

        // 3. แก้ค่า แล้วบันทึก
        role.NameTh = request.NameTh.Trim();
        role.NameEn = request.NameEn.TrimToNull();
        role.Icon = request.Icon.TrimToNull();
        role.IsActive = isActive;

        await db.SaveChangesAsync(ct);

        // 4. ส่งผลกลับ
        var counts = await CountUsersAsync([id], ct);
        return ToResponse(role, counts.GetValueOrDefault(id));
    }

    public async Task<ServiceResult<RoleResponse>> DeleteRoleAsync(Guid id, CancellationToken ct)
    {
        // 1. หา role
        var role = await FindRoleAsync(id, ct);

        if (role is null)
        {
            return ErrorStatus.NotFound;
        }

        // 2. ตรวจกติกา
        if (role.IsSystem)
        {
            return ErrorStatus.SystemProtected;
        }

        if (role.IsSuperAdmin)
        {
            return ErrorStatus.SuperAdminProtected;
        }

        var hasUsers = await db.UserRoles.AnyAsync(
            ur => ur.RoleId == id && db.Users.Any(u => u.Id == ur.UserId), ct
        );

        if (hasUsers)
        {
            return ErrorStatus.InUse;
        }

        // 3. ลบ (interceptor เปลี่ยนเป็น soft delete)
        db.Roles.Remove(role);
        await db.SaveChangesAsync(ct);

        return ToResponse(role, default);   // ลบได้เมื่อไม่มีผู้ใช้เท่านั้น
    }

    // หา role เพื่อแก้หรือลบ (ติดตามการแก้ไข เพื่อให้ SaveChanges บันทึกได้)
    private Task<Role?> FindRoleAsync(Guid id, CancellationToken ct) =>
        db.Roles.SingleOrDefaultAsync(x => x.Id == id, ct);

    // แปลง entity เป็น response (เขียนไว้ที่เดียว)
    private static RoleResponse ToResponse(Role x, UserCounts counts) =>
        new(x.Id, x.Code, x.NameTh, x.NameEn, x.Icon, x.IsActive, x.IsSuperAdmin, x.IsSystem,
            counts.Active, counts.Inactive);

    private readonly record struct UserCounts(int Active, int Inactive);

    // จำนวนผู้ใช้ (ไม่รวมที่ถูกลบ) ของแต่ละ role แยกใช้งาน/ปิดใช้งาน ด้วย query แบบ group เดียว
    // role ที่ไม่มีผู้ใช้ไม่อยู่ในผลลัพธ์ (ใช้ GetValueOrDefault ได้ 0 ทั้งคู่)
    private async Task<Dictionary<Guid, UserCounts>> CountUsersAsync(IEnumerable<Guid> roleIds, CancellationToken ct)
    {
        var ids = roleIds.ToList();

        var rows = await (
                from ur in db.UserRoles
                join u in db.Users on ur.UserId equals u.Id
                where ids.Contains(ur.RoleId)
                group u by ur.RoleId into g
                select new
                {
                    RoleId = g.Key,
                    Active = g.Count(u => u.IsActive),
                    Inactive = g.Count(u => !u.IsActive)
                })
            .ToListAsync(ct);

        return rows.ToDictionary(x => x.RoleId, x => new UserCounts(x.Active, x.Inactive));
    }

    // role พร้อม permission ที่ได้รับ (เรียงตาม module และ code)
    private async Task<RoleDetailResponse> ToDetailAsync(Role role, CancellationToken ct)
    {
        var permissions = await (
                from pr in db.PermissionRoles
                join p in db.Permissions on pr.PermissionId equals p.Id
                where pr.RoleId == role.Id
                orderby p.Module, p.Code
                select p)
            .AsNoTracking()
            .ToListAsync(ct);

        var counts = await CountUsersAsync([role.Id], ct);

        return new RoleDetailResponse(
            role.Id, role.Code, role.NameTh, role.NameEn, role.Icon, role.IsActive, role.IsSuperAdmin, role.IsSystem,
            counts.GetValueOrDefault(role.Id).Active, counts.GetValueOrDefault(role.Id).Inactive,
            permissions.Select(PermissionResponse.From).ToList());
    }
}
