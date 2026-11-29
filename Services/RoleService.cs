using galaxy_api.Data;
using galaxy_api.Interfaces;
using Microsoft.EntityFrameworkCore;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Responses;
using galaxy_api.Dtos.Requests;
using galaxy_api.Entities;
using Npgsql;

namespace galaxy_api.Services;

public class RoleService(AppDbContext db) : IRoleService
{
    public async Task<List<RoleResponse>> GetRolesAsync(CancellationToken ct)
    {
        return await db.Roles
            .OrderBy(x => x.Code)
            .Select(x => new RoleResponse(
                x.Id, x.Code, x.NameTh, x.NameEn, x.IsActive, x.IsSuperAdmin, x.IsSystem))
            .ToListAsync(ct);
    }

    public async Task<CreateRolesResult> CreateRolesAsync(CreateRolesRequest request, CancellationToken ct)
    {
        var roles = request.Roles
            .Select(x => new Role
            {
                Code = x.Code,
                NameTh = x.NameTh.Trim(),
                NameEn = string.IsNullOrWhiteSpace(x.NameEn) ? null : x.NameEn.Trim()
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

        var created = roles
            .Select(x => new RoleResponse(
                x.Id, x.Code, x.NameTh, x.NameEn, x.IsActive, x.IsSuperAdmin, x.IsSystem))
            .ToList();

        return new CreateRolesResult(created, []);
    }

    public async Task<RoleResponse?> GetRoleByIdAsync(Guid id, CancellationToken ct)
    {
        return await db.Roles
            .Where(x => x.Id == id)
            .Select(x => new RoleResponse(
                x.Id,
                x.Code,
                x.NameTh,
                x.NameEn,
                x.IsActive,
                x.IsSuperAdmin,
                x.IsSystem
            ))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<UpdateRoleResult> UpdateRoleAsync(Guid id, UpdateRoleRequest request, CancellationToken ct)
    {
        // 1. หา role
        var role = await db.Roles.SingleOrDefaultAsync(x => x.Id == id, ct);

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
        role.NameEn = string.IsNullOrWhiteSpace(request.NameEn) ? null : request.NameEn.Trim();
        role.IsActive = isActive;

        await db.SaveChangesAsync(ct);

        // 4. ส่งผลกลับ
        return new UpdateRoleResult(
            UpdateRoleStatus.Updated,
            new RoleResponse(
                role.Id, role.Code, role.NameTh, role.NameEn,
                role.IsActive, role.IsSuperAdmin, role.IsSystem));
    }

    public async Task<DeleteRoleStatus> DeleteRoleAsync(Guid id, CancellationToken ct)
    {
        // 1. หา role
        var role = await db.Roles.SingleOrDefaultAsync(x => x.Id == id, ct);

        if (role is null)
        {
            return DeleteRoleStatus.NotFound;
        }

        // 2. ตรวจกติกา
        if (role.IsSystem)
        {
            return DeleteRoleStatus.SystemRole;
        }

        if (role.IsSuperAdmin)
        {
            return DeleteRoleStatus.SuperAdminRole;
        }

        var hasUsers = await db.UserRoles.AnyAsync(
            ur => ur.RoleId == id && db.Users.Any(u => u.Id == ur.UserId), ct
        );

        if (hasUsers)
        {
            return DeleteRoleStatus.HasUsers;
        }

        // 3. ลบ (interceptor เปลี่ยนเป็น soft delete)
        db.Roles.Remove(role);
        await db.SaveChangesAsync(ct);

        return DeleteRoleStatus.Deleted;
    }
}