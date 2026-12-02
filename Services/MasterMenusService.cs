using galaxy_api.Data;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Entities;
using galaxy_api.Extensions;
using galaxy_api.Interfaces;
using galaxy_api.Resources;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace galaxy_api.Services;

public class MasterMenusService(AppDbContext db) : IMasterMenusService
{
    public async Task<List<MasterMenusResponse>> GetMenusAsync(CancellationToken ct)
    {
        var menus = await db.MasterMenus.AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Code)
            .ToListAsync(ct);

        var childrenOf = menus.Where(x => x.ParentId is not null).ToLookup(x => x.ParentId!.Value);

        return menus
            .Where(x => x.ParentId is null)
            .Select(x => new MasterMenusResponse(MasterMenuItem.From(x))
            {
                Children = childrenOf[x.Id].Select(MasterMenuItem.From).ToList()
            })
            .ToList();
    }

    public async Task<ServiceResult<MasterMenusDetailResponse>> GetMenuByIdAsync(Guid id, CancellationToken ct)
    {
        var menu = await db.MasterMenus.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

        return menu is null
            ? ErrorStatus.NotFound
            : await ToDetailAsync(menu, ct);
    }

    public async Task<ServiceResult<MasterMenusDetailResponse>> CreateMenuAsync(CreateMasterMenuRequest request, CancellationToken ct)
    {
        var menu = new MasterMenu { Code = request.Code, NameTh = request.NameTh.Trim() };
        Apply(menu, request);

        var invalid = await CheckParentAndPermissionsAsync(menu.Id, request, ct);
        if (invalid is not null) return invalid;

        db.MasterMenus.Add(menu);
        return await SaveAsync(menu, request, ct);
    }

    public async Task<ServiceResult<MasterMenusDetailResponse>> UpdateMenuAsync(Guid id, UpdateMasterMenuRequest request, CancellationToken ct)
    {
        var menu = await db.MasterMenus.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (menu is null) return ErrorStatus.NotFound;

        var invalid = await CheckParentAndPermissionsAsync(id, request, ct);
        if (invalid is not null) return invalid;

        Apply(menu, request);
        menu.IsActive = request.IsActive!.Value;

        return await SaveAsync(menu, request, ct);
    }

    public async Task<ServiceResult<MasterMenuItem>> DeleteMenuAsync(Guid id, CancellationToken ct)
    {
        var menu = await db.MasterMenus.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (menu is null) return ErrorStatus.NotFound;

        if (await db.MasterMenus.AnyAsync(x => x.ParentId == id, ct))
        {
            return ErrorStatus.InUse;
        }

        // interceptor เปลี่ยนเป็น soft delete
        db.MasterMenus.Remove(menu);
        await db.SaveChangesAsync(ct);

        return MasterMenuItem.From(menu);
    }

    // ค่าที่ create และ update ใช้ร่วมกัน
    private static void Apply(MasterMenu menu, MasterMenuBody request)
    {
        menu.NameTh = request.NameTh.Trim();
        menu.NameEn = request.NameEn.TrimToNull();
        menu.Route = request.Route.TrimToNull();
        menu.Icon = request.Icon.TrimToNull();
        menu.SortOrder = request.SortOrder;
        menu.ParentId = request.ParentId;
    }

    // เมนูแม่ต้องมีอยู่และเป็นระดับบนสุด เมนูที่มีเมนูย่อยย้ายไปเป็นเมนูย่อยไม่ได้ และ permissionIds ต้องมีอยู่จริง
    private async Task<ServiceFailure?> CheckParentAndPermissionsAsync(Guid id, MasterMenuBody request, CancellationToken ct)
    {
        const string parentField = nameof(MasterMenuBody.ParentId);

        if (request.ParentId is Guid parentId)
        {
            if (parentId == id) return ServiceFailure.InvalidField(parentField, MessageKeys.ParentNotTopLevel);

            var parent = await db.MasterMenus.AsNoTracking()
                .Where(x => x.Id == parentId)
                .Select(x => new { x.ParentId })
                .SingleOrDefaultAsync(ct);

            if (parent is null) return ServiceFailure.MissingReferences(parentField, MessageKeys.MasterMenu, [parentId]);
            if (parent.ParentId is not null) return ServiceFailure.InvalidField(parentField, MessageKeys.ParentNotTopLevel);

            if (await db.MasterMenus.AnyAsync(x => x.ParentId == id, ct))
            {
                return ServiceFailure.InvalidField(parentField, MessageKeys.ParentHasChildren);
            }
        }

        var permissionIds = request.PermissionIds.Distinct().ToList();
        var found = await db.Permissions
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(ct);
        var missing = permissionIds.Except(found).ToList();

        return missing.Count > 0
            ? ServiceFailure.MissingReferences(nameof(MasterMenuBody.PermissionIds), MessageKeys.Permission, missing)
            : null;
    }

    // บันทึกเมนู แล้วแทนที่สิทธิ์ทั้งชุด (id ของเมนูใหม่ได้จากฐานหลังบันทึกครั้งแรก จึงบันทึก 2 ครั้งใน transaction เดียว)
    private async Task<ServiceResult<MasterMenusDetailResponse>> SaveAsync(MasterMenu menu, MasterMenuBody request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_master_menus_code" or "ix_master_menus_route"
        } pg)
        {
            var value = pg.ConstraintName == "ix_master_menus_code" ? menu.Code : menu.Route!;
            return ErrorStatus.AlreadyExists.WithValues([value]);
        }

        var permissionIds = request.PermissionIds.Distinct().ToList();
        var current = await db.MenuPermissions.Where(x => x.MenuId == menu.Id).ToListAsync(ct);
        db.MenuPermissions.RemoveRange(current.Where(x => !permissionIds.Contains(x.PermissionId)));
        db.MenuPermissions.AddRange(permissionIds
            .Where(pid => current.All(x => x.PermissionId != pid))
            .Select(pid => new MenuPermission { MenuId = menu.Id, PermissionId = pid }));
        await db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);

        return await ToDetailAsync(menu, ct);
    }

    private async Task<MasterMenusDetailResponse> ToDetailAsync(MasterMenu x, CancellationToken ct)
    {
        var permissions = await (
                from mp in db.MenuPermissions
                join p in db.Permissions on mp.PermissionId equals p.Id
                where mp.MenuId == x.Id
                orderby p.Module, p.Code
                select p)
            .AsNoTracking()
            .ToListAsync(ct);

        return new MasterMenusDetailResponse(MasterMenuItem.From(x))
        {
            Permissions = permissions.Select(PermissionResponse.From).ToList()
        };
    }
}
