using galaxy_api.Data;
using galaxy_api.Interfaces;
using Microsoft.EntityFrameworkCore;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Responses;
using galaxy_api.Dtos.Requests;
using galaxy_api.Entities;
using galaxy_api.Extensions;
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

        var items = await query
            .OrderBy(x => x.Code)
            .ThenBy(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => ToResponse(x))
            .ToListAsync(ct);

        return new PagedResult<RoleResponse>(items, new PageMeta(request.Page, request.PageSize, total));
    }

    // ทีละรายการ: ใช้ขั้นตอนเดียวกับแบบหลายรายการ
    public Task<CreateRolesResult> CreateRoleAsync(CreateRoleItem request, CancellationToken ct) =>
        CreateRolesAsync(new CreateRolesRequest { Roles = [request] }, ct);

    public async Task<CreateRolesResult> CreateRolesAsync(CreateRolesRequest request, CancellationToken ct)
    {
        var roles = request.Roles
            .Select(x => new Role
            {
                Code = x.Code,
                NameTh = x.NameTh.Trim(),
                NameEn = x.NameEn.TrimToNull()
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

            return new CreateRolesResult([], duplicates);
        }

        var created = roles.Select(ToResponse).ToList();

        return new CreateRolesResult(created, []);
    }

    public async Task<RoleDetailResponse?> GetRoleByIdAsync(Guid id, CancellationToken ct)
    {
        var role = await db.Roles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        return role is null ? null : await ToDetailAsync(role, ct);
    }

    // แทนที่ permission ของ role ทั้งชุด
    public async Task<SetRolePermissionsResult> SetPermissionsAsync(
        Guid id, RolePermissionsRequest request, CancellationToken ct)
    {
        var role = await FindRoleAsync(id, ct);
        if (role is null) return new SetRolePermissionsResult(SetRolePermissionsStatus.NotFound);
        if (role.IsSystem) return new SetRolePermissionsResult(SetRolePermissionsStatus.SystemRole);

        var permissionIds = request.PermissionIds.Distinct().ToList();

        var found = await db.Permissions
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(ct);
        var missing = permissionIds.Except(found).ToList();
        if (missing.Count > 0)
        {
            return new SetRolePermissionsResult(SetRolePermissionsStatus.PermissionsNotFound, MissingPermissionIds: missing);
        }

        var current = await db.PermissionRoles.Where(pr => pr.RoleId == id).ToListAsync(ct);
        db.PermissionRoles.RemoveRange(current.Where(pr => !permissionIds.Contains(pr.PermissionId)));
        db.PermissionRoles.AddRange(permissionIds
            .Where(pid => current.All(pr => pr.PermissionId != pid))
            .Select(pid => new PermissionRole { RoleId = id, PermissionId = pid }));

        await db.SaveChangesAsync(ct);

        return new SetRolePermissionsResult(SetRolePermissionsStatus.Updated, await ToDetailAsync(role, ct));
    }

    public async Task<UpdateRoleResult> UpdateRoleAsync(Guid id, UpdateRoleRequest request, CancellationToken ct)
    {
        // 1. หา role
        var role = await FindRoleAsync(id, ct);

        if (role is null)
        {
            return new UpdateRoleResult(UpdateRoleStatus.NotFound);
        }

        // 2. ตรวจกติกา
        if (role.IsSystem)
        {
            return new UpdateRoleResult(UpdateRoleStatus.SystemRole);
        }

        var isActive = request.IsActive!.Value;

        if (role.IsSuperAdmin && !isActive)
        {
            return new UpdateRoleResult(UpdateRoleStatus.CannotDisableSuperAdmin);
        }

        // 3. แก้ค่า แล้วบันทึก
        role.NameTh = request.NameTh.Trim();
        role.NameEn = request.NameEn.TrimToNull();
        role.IsActive = isActive;

        await db.SaveChangesAsync(ct);

        // 4. ส่งผลกลับ
        return new UpdateRoleResult(
            UpdateRoleStatus.Updated,
            ToResponse(role));
    }

    public async Task<DeleteRoleResult> DeleteRoleAsync(Guid id, CancellationToken ct)
    {
        // 1. หา role
        var role = await FindRoleAsync(id, ct);

        if (role is null)
        {
            return new DeleteRoleResult(DeleteRoleStatus.NotFound);
        }

        // 2. ตรวจกติกา
        if (role.IsSystem)
        {
            return new DeleteRoleResult(DeleteRoleStatus.SystemRole);
        }

        if (role.IsSuperAdmin)
        {
            return new DeleteRoleResult(DeleteRoleStatus.SuperAdminRole);
        }

        var hasUsers = await db.UserRoles.AnyAsync(
            ur => ur.RoleId == id && db.Users.Any(u => u.Id == ur.UserId), ct
        );

        if (hasUsers)
        {
            return new DeleteRoleResult(DeleteRoleStatus.HasUsers);
        }

        // 3. ลบ (interceptor เปลี่ยนเป็น soft delete)
        db.Roles.Remove(role);
        await db.SaveChangesAsync(ct);

        return new DeleteRoleResult(DeleteRoleStatus.Deleted, ToResponse(role));
    }

    // หา role เพื่อแก้หรือลบ (ติดตามการแก้ไข เพื่อให้ SaveChanges บันทึกได้)
    private Task<Role?> FindRoleAsync(Guid id, CancellationToken ct) =>
        db.Roles.SingleOrDefaultAsync(x => x.Id == id, ct);

    // แปลง entity เป็น response (เขียนไว้ที่เดียว)
    private static RoleResponse ToResponse(Role x) =>
        new(x.Id, x.Code, x.NameTh, x.NameEn, x.IsActive, x.IsSuperAdmin, x.IsSystem);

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

        return new RoleDetailResponse(
            role.Id, role.Code, role.NameTh, role.NameEn, role.IsActive, role.IsSuperAdmin, role.IsSystem,
            permissions.Select(PermissionResponse.From).ToList());
    }
}
