using galaxy_api.Data;
using galaxy_api.Data.Seed;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Entities;
using galaxy_api.Extensions;
using galaxy_api.Interfaces;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace galaxy_api.Services;

public class UserService(
    AppDbContext db, IPasswordHasher<User> passwordHasher, ICurrentUser currentUser) : IUserService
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

        if (request.RoleId is Guid roleId)
        {
            // role ที่ถูกลบแล้วไม่นับ (query filter ของ Roles)
            query = query.Where(x => db.UserRoles.Any(ur =>
                ur.UserId == x.Id && ur.RoleId == roleId && db.Roles.Any(r => r.Id == roleId)));
        }

        if (request.DepartmentId is Guid departmentId)
        {
            query = query.Where(x => x.DepartmentId == departmentId);
        }

        var total = await query.CountAsync(ct);

        var users = await query
            // ผู้ใช้ที่สร้างล่าสุดขึ้นก่อน (id กันลำดับสลับเมื่อเวลาเท่ากัน)
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var roles = await LoadRolesAsync(users.Select(x => x.Id), ct);
        var departments = await LoadDepartmentsAsync(users, ct);
        var items = users.Select(x => ToResponse(x, roles, departments)).ToList();

        return new PagedResult<UserResponse>(items, new PageMeta(request.Page, request.PageSize, total));
    }

    // ผู้ใช้ที่ login อยู่ (จาก sub ใน token) ถ้าไม่รู้ว่าใคร หรือถูกลบหรือปิดใช้งานแล้ว = 401
    public async Task<ServiceResult<UserResponse>> GetMeAsync(CancellationToken ct)
    {
        if (currentUser.UserId is not Guid userId) return ErrorStatus.Unauthorized;

        var result = await GetUserByIdAsync(userId, ct);
        if (!result.IsSuccess || !result.Data!.IsActive) return ErrorStatus.Unauthorized;

        return result;
    }

    public async Task<ServiceResult<UserResponse>> GetUserByIdAsync(Guid id, CancellationToken ct)
    {
        var user = await VisibleUsers().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null) return ErrorStatus.NotFound;

        return await ToResponseAsync(user, ct);
    }

    public async Task<ServiceResult<UserResponse>> CreateUserAsync(CreateUserRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var roleIds = request.RoleIds.Distinct().ToList();

        var missingRoles = await FindMissingRolesAsync(roleIds, ct);
        if (missingRoles.Count > 0)
        {
            return MissingRoles(missingRoles);
        }

        if (!await db.MasterDepartments.AnyAsync(x => x.Id == request.DepartmentId, ct))
        {
            return MissingDepartment(request.DepartmentId!.Value);
        }

        if (await EmailTakenAsync(email, exceptUserId: null, ct))
        {
            return EmailExists(email);
        }

        var user = new User
        {
            Name = request.Name.Trim(),
            Email = email,
            Phone = request.Phone,
            DepartmentId = request.DepartmentId,
            PasswordHash = "",
            MustChangePassword = true      // ต้องเปลี่ยนรหัสผ่านเมื่อล็อกอินครั้งแรก
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        // บันทึกผู้ใช้และ role ใน transaction เดียว (id ของผู้ใช้มาจากฐาน)
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        db.Users.Add(user);
        if (!await TrySaveAsync(ct))
        {
            return EmailExists(email);
        }

        db.UserRoles.AddRange(roleIds.Select(roleId => new UserRole { UserId = user.Id, RoleId = roleId }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await ToResponseAsync(user, ct);
    }

    public async Task<ServiceResult<UserResponse>> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        var user = await VisibleUsers().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null)
        {
            return ErrorStatus.NotFound;
        }

        var email = request.Email.Trim();
        var roleIds = request.RoleIds.Distinct().ToList();
        var isActive = request.IsActive!.Value;

        var missingRoles = await FindMissingRolesAsync(roleIds, ct);
        if (missingRoles.Count > 0)
        {
            return MissingRoles(missingRoles);
        }

        if (!await db.MasterDepartments.AnyAsync(x => x.Id == request.DepartmentId, ct))
        {
            return MissingDepartment(request.DepartmentId!.Value);
        }

        if (await EmailTakenAsync(email, exceptUserId: id, ct))
        {
            return EmailExists(email);
        }

        // ถ้าผู้ใช้นี้เป็น super admin ที่ใช้งานได้ และหลังแก้จะไม่ใช่แล้ว ต้องมีคนอื่นเหลืออยู่
        var staysSuperAdmin = isActive && await GrantsSuperAdminAsync(roleIds, ct);
        if (!staysSuperAdmin && await IsLastActiveSuperAdminAsync(id, ct))
        {
            return ErrorStatus.LastSuperAdmin;
        }

        user.Name = request.Name.Trim();
        user.Email = email;
        user.Phone = request.Phone;
        user.DepartmentId = request.DepartmentId;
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
            return EmailExists(email);
        }

        return await ToResponseAsync(user, ct);
    }

    public async Task<ServiceResult<UserResponse>> DeleteUserAsync(Guid id, CancellationToken ct)
    {
        var user = await VisibleUsers().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (user is null)
        {
            return ErrorStatus.NotFound;
        }

        if (await IsLastActiveSuperAdminAsync(id, ct))
        {
            return ErrorStatus.LastSuperAdmin;
        }

        // เก็บข้อมูลก่อนลบไว้ส่งกลับ
        var deleted = await ToResponseAsync(user, ct);

        // AuditInterceptor เปลี่ยนเป็น soft delete (แถวใน user_roles ยังเก็บไว้)
        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);

        return deleted;
    }

    private static ServiceResult<UserResponse> MissingRoles(List<Guid> roleIds) =>
        ServiceFailure.MissingReferences(
            nameof(CreateUserRequest.RoleIds), MessageKeys.Role, roleIds);

    private static ServiceResult<UserResponse> MissingDepartment(Guid departmentId) =>
        ServiceFailure.MissingReferences(
            nameof(CreateUserRequest.DepartmentId), MessageKeys.Department, [departmentId]);

    private static ServiceResult<UserResponse> EmailExists(string email) =>
        ErrorStatus.AlreadyExists.WithValues([email]);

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
                    Role = new UserRoleResponse(r.Id, r.Code, r.NameTh, r.NameEn, r.Icon, r.IsActive, r.IsSuperAdmin)
                })
            .ToListAsync(ct);

        return rows.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.Role).ToList());
    }

    private async Task<UserResponse> ToResponseAsync(User user, CancellationToken ct) =>
        ToResponse(user, await LoadRolesAsync([user.Id], ct), await LoadDepartmentsAsync([user], ct));

    // แผนกของผู้ใช้ในรายการ (ผู้ใช้ที่ไม่มีแผนกจะไม่อยู่ในผลลัพธ์)
    private async Task<Dictionary<Guid, MasterDepartmentResponse>> LoadDepartmentsAsync(
        IReadOnlyCollection<User> users, CancellationToken ct)
    {
        var ids = users.Where(u => u.DepartmentId is not null).Select(u => u.DepartmentId!.Value).Distinct().ToList();

        return await db.MasterDepartments.AsNoTracking()
            .Where(d => ids.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, MasterDepartmentResponse.From, ct);
    }

    private static UserResponse ToResponse(
        User x, Dictionary<Guid, List<UserRoleResponse>> roles, Dictionary<Guid, MasterDepartmentResponse> departments) =>
        new(x.Id, x.Name, x.Email, x.Phone, x.IsActive, x.MustChangePassword, x.LastLoginAt,
            x.DepartmentId is Guid departmentId ? departments.GetValueOrDefault(departmentId) : null,
            roles.GetValueOrDefault(x.Id) ?? []);
}
