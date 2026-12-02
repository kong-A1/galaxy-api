using galaxy_api.Data;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Extensions;
using galaxy_api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace galaxy_api.Services;

// permission เพิ่มหรือลบผ่าน seed เท่านั้น (code ใช้ตรวจสิทธิ์ในโค้ด) API แก้ได้แค่ข้อความและสถานะ
public class PermissionService(AppDbContext db) : IPermissionService
{
    public async Task<PagedResult<PermissionResponse>> GetPermissionsAsync(
        PermissionListRequest request, CancellationToken ct)
    {
        var query = db.Permissions.AsNoTracking();

        var q = request.Q.TrimToNull();
        if (q is not null)
        {
            var pattern = $"%{q.EscapeLike()}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.Code, pattern, @"\") ||
                EF.Functions.ILike(x.NameTh, pattern, @"\") ||
                (x.NameEn != null && EF.Functions.ILike(x.NameEn, pattern, @"\")));
        }

        var module = request.Module.TrimToNull();
        if (module is not null)
        {
            query = query.Where(x => x.Module == module);
        }

        if (request.IsActive is bool isActive)
        {
            query = query.Where(x => x.IsActive == isActive);
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderBy(x => x.Module)
            .ThenBy(x => x.Code)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => PermissionResponse.From(x))
            .ToListAsync(ct);

        return new PagedResult<PermissionResponse>(items, new PageMeta(request.Page, request.PageSize, total));
    }

    public async Task<ServiceResult<PermissionResponse>> GetPermissionByIdAsync(Guid id, CancellationToken ct)
    {
        var permission = await db.Permissions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

        return permission is null
            ? ErrorStatus.NotFound
            : PermissionResponse.From(permission);
    }

    public async Task<ServiceResult<PermissionResponse>> UpdatePermissionAsync(
        Guid id, UpdatePermissionRequest request, CancellationToken ct)
    {
        var permission = await db.Permissions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (permission is null) return ErrorStatus.NotFound;

        permission.NameTh = request.NameTh.Trim();
        permission.NameEn = request.NameEn.TrimToNull();
        permission.Description = request.Description.TrimToNull();
        permission.IsActive = request.IsActive!.Value;

        await db.SaveChangesAsync(ct);

        return PermissionResponse.From(permission);
    }
}
