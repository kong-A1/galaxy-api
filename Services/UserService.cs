using galaxy_api.Data;
using galaxy_api.Data.Seed;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Entities;
using galaxy_api.Extensions;
using galaxy_api.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace galaxy_api.Services;

public class UserService(AppDbContext db, IPasswordHasher<User> passwordHasher) : IUserService
{
    // unique index บน lower(email) ที่ยังไม่ถูกลบ (สร้างใน migration AddUsersEmailLowerIndex)
    private const string EmailIndex = "ux_users_email_lower";

    public async Task<PagedResult<UserResponse>> GetUsersAsync(UserListRequest request, CancellationToken ct)
    {
        var query = VisibleUsers().AsNoTracking();

        // คำค้นหา: อยู่ในส่วนใดก็ได้ของชื่อหรือ email (ILIKE = ไม่สนตัวพิมพ์เล็กใหญ่)
        var q = request.Q.TrimToNull();
        if (q is not null)
        {
            var pattern = $"%{q.EscapeLike()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.Name, pattern, @"\") ||
                EF.Functions.ILike(x.Email, pattern, @"\"));
        }

        if (request.IsActive is bool isActive)
        {
            query = query.Where(x => x.IsActive == isActive);
        }

        var total = await query.CountAsync(ct);

        var users = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var roles = await LoadRolesAsync(users.Select(x => x.Id), ct);
        var items = users.Select(x => ToResponse(x, roles)).ToList();

        return new PagedResult<UserResponse>(items, new PageMeta(request.Page, request.PageSize, total));
    }

    public async Task<UserResponse?> GetUserByIdAsync(Guid id, CancellationToken ct)
    {
        var user = await VisibleUsers().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return null;

        return ToResponse(user, await LoadRolesAsync([user.Id], ct));
    }

    public async Task<CreateUserResult> CreateUserAsync(CreateUserRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var roleIds = request.RoleIds.Distinct().ToList();

        var missingRoles = await FindMissingRolesAsync(roleIds, ct);
        if (missingRoles.Count > 0)
        {
            return new CreateUserResult(CreateUserStatus.RolesNotFound, MissingRoleIds: missingRoles);
        }

        if (await EmailTakenAsync(email, exceptUserId: null, ct))
        {
            return new CreateUserResult(CreateUserStatus.EmailExists);
        }

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = "",
            MustChangePassword = true      // ต้องเปลี่ยนรหัสผ่านเมื่อล็อกอินครั้งแรก
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        // บันทึกผู้ใช้และ role ใน transaction เดียว (id ของผู้ใช้มาจากฐาน)
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        db.Users.Add(user);
        if (!await TrySaveAsync(ct))
        {
            return new CreateUserResult(CreateUserStatus.EmailExists);
        }

        db.UserRoles.AddRange(roleIds.Select(roleId => new UserRole { UserId = user.Id, RoleId = roleId }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return new CreateUserResult(CreateUserStatus.Created, ToResponse(user, await LoadRolesAsync([user.Id], ct)));
    }

    public async Task<UpdateUserResult> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        var user = await VisibleUsers().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null)
        {
            return new UpdateUserResult(UpdateUserStatus.NotFound);
        }

        var email = request.Email.Trim();
        var roleIds = request.RoleIds.Distinct().ToList();
        var isActive = request.IsActive!.Value;

        var missingRoles = await FindMissingRolesAsync(roleIds, ct);
        if (missingRoles.Count > 0)
        {
            return new UpdateUserResult(UpdateUserStatus.RolesNotFound, MissingRoleIds: missingRoles);
        }

        if (await EmailTakenAsync(email, exceptUserId: id, ct))
        {
            return new UpdateUserResult(UpdateUserStatus.EmailExists);
        }

        // ถ้าผู้ใช้นี้เป็น super admin ที่ใช้งานได้ และหลังแก้จะไม่ใช่แล้ว ต้องมีคนอื่นเหลืออยู่
        var staysSuperAdmin = isActive && await GrantsSuperAdminAsync(roleIds, ct);
        if (!staysSuperAdmin && await IsLastActiveSuperAdminAsync(id, ct))
        {
            return new UpdateUserResult(UpdateUserStatus.LastSuperAdmin);
        }

        user.Name = request.Name.Trim();
        user.Email = email;
        user.IsActive = isActive;

        // แทนที่ role ทั้งชุด (ไม่แตะแถวของ role ที่ถูกลบไปแล้ว)
        var current = await db.UserRoles
            .Where(ur => ur.UserId == id && db.Roles.Any(r => r.Id == ur.RoleId))
            .ToListAsync(ct);
        db.UserRoles.RemoveRange(current.Where(ur => !roleIds.Contains(ur.RoleId)));
        db.UserRoles.AddRange(roleIds
            .Where(roleId => current.All(ur => ur.RoleId != roleId))
            .Select(roleId => new UserRole { UserId = id, RoleId = roleId }));

        if (!await TrySaveAsync(ct))
        {
            return new UpdateUserResult(UpdateUserStatus.EmailExists);
        }

        return new UpdateUserResult(UpdateUserStatus.Updated, ToResponse(user, await LoadRolesAsync([id], ct)));
    }

    public async Task<DeleteUserResult> DeleteUserAsync(Guid id, CancellationToken ct)
    {
        var user = await VisibleUsers().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null)
        {
            return new DeleteUserResult(DeleteUserStatus.NotFound);
        }

        if (await IsLastActiveSuperAdminAsync(id, ct))
        {
            return new DeleteUserResult(DeleteUserStatus.LastSuperAdmin);
        }

        // เก็บข้อมูลก่อนลบไว้ส่งกลับ
        var deleted = ToResponse(user, await LoadRolesAsync([id], ct));

        // AuditInterceptor เปลี่ยนเป็น soft delete (แถวใน user_roles ยังเก็บไว้)
        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);

        return new DeleteUserResult(DeleteUserStatus.Deleted, deleted);
    }

    // ผู้ใช้ที่ API มองเห็น: ไม่รวม system user
    private IQueryable<User> VisibleUsers() =>
        db.Users.Where(x => x.Email != SeedData.SystemUserEmail);

    // ผู้ใช้ที่ใช้งานได้และถือ role super admin ที่ใช้งานได้
    private IQueryable<User> ActiveSuperAdmins() =>
        VisibleUsers().Where(u => u.IsActive && db.UserRoles.Any(ur =>
            ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.IsSuperAdmin && r.IsActive)));

    // ผู้ใช้นี้เป็น super admin ที่ใช้งานได้ และไม่มีคนอื่นเหลืออยู่
    private async Task<bool> IsLastActiveSuperAdminAsync(Guid userId, CancellationToken ct) =>
        await ActiveSuperAdmins().AnyAsync(u => u.Id == userId, ct) &&
        !await ActiveSuperAdmins().AnyAsync(u => u.Id != userId, ct);

    private Task<bool> GrantsSuperAdminAsync(List<Guid> roleIds, CancellationToken ct) =>
        db.Roles.AnyAsync(r => roleIds.Contains(r.Id) && r.IsSuperAdmin && r.IsActive, ct);

    private Task<bool> EmailTakenAsync(string email, Guid? exceptUserId, CancellationToken ct)
    {
        var lower = email.ToLowerInvariant();
        return db.Users.AnyAsync(x => x.Email.ToLower() == lower && x.Id != exceptUserId, ct);
    }

    private async Task<List<Guid>> FindMissingRolesAsync(List<Guid> roleIds, CancellationToken ct)
    {
        if (roleIds.Count == 0) return [];

        var found = await db.Roles.Where(r => roleIds.Contains(r.Id)).Select(r => r.Id).ToListAsync(ct);
        return roleIds.Except(found).ToList();
    }

    // บันทึก ถ้า email ชนกับคนอื่นในจังหวะเดียวกัน คืน false
    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: EmailIndex
        })
        {
            return false;
        }
    }

    // role ของผู้ใช้หลายคน (เฉพาะ role ที่ยังไม่ถูกลบ) เรียงตาม code
    private async Task<Dictionary<Guid, List<UserRoleResponse>>> LoadRolesAsync(
        IEnumerable<Guid> userIds, CancellationToken ct)
    {
        var ids = userIds.ToList();

        var rows = await (
                from ur in db.UserRoles
                join r in db.Roles on ur.RoleId equals r.Id
                where ids.Contains(ur.UserId)
                orderby r.Code
                select new
                {
                    ur.UserId,
                    Role = new UserRoleResponse(r.Id, r.Code, r.NameTh, r.NameEn, r.IsActive, r.IsSuperAdmin)
                })
            .ToListAsync(ct);

        return rows.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.Role).ToList());
    }

    private static UserResponse ToResponse(User x, Dictionary<Guid, List<UserRoleResponse>> roles) =>
        new(x.Id, x.Name, x.Email, x.IsActive, x.MustChangePassword, x.LastLoginAt,
            roles.GetValueOrDefault(x.Id) ?? []);
}
