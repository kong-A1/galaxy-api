using galaxy_api.Data;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Entities;
using galaxy_api.Extensions;
using galaxy_api.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace galaxy_api.Services;

public class MasterDepartmentsService(AppDbContext db) : IMasterDepartmentsService
{
    public async Task<PagedResult<MasterDepartmentResponse>> GetDepartmentsAsync(
        MasterDepartmentListRequest request, CancellationToken ct)
    {
        var query = db.MasterDepartments.AsNoTracking();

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

        var total = await query.CountAsync(ct);
        var items = await query
            // ที่สร้างล่าสุดขึ้นก่อน แถวที่สร้างพร้อมกัน (เช่นจาก seed) เรียงต่อด้วย code
            .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Code).ThenBy(x => x.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(x => MasterDepartmentResponse.From(x))
            .ToListAsync(ct);

        return new PagedResult<MasterDepartmentResponse>(items, new PageMeta(request.Page, request.PageSize, total));
    }

    public async Task<ServiceResult<MasterDepartmentResponse>> GetDepartmentByIdAsync(Guid id, CancellationToken ct)
    {
        var department = await db.MasterDepartments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);

        return department is null ? ErrorStatus.NotFound : MasterDepartmentResponse.From(department);
    }

    public async Task<ServiceResult<MasterDepartmentResponse>> CreateDepartmentAsync(
        CreateMasterDepartmentRequest request, CancellationToken ct)
    {
        var department = new MasterDepartment
        {
            Code = request.Code,
            NameTh = request.NameTh.Trim(),
            NameEn = request.NameEn.TrimToNull()
        };
        db.MasterDepartments.Add(department);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_master_departments_code"
        })
        {
            return ErrorStatus.AlreadyExists.WithValues([department.Code]);
        }

        return MasterDepartmentResponse.From(department);
    }

    public async Task<ServiceResult<MasterDepartmentResponse>> UpdateDepartmentAsync(
        Guid id, UpdateMasterDepartmentRequest request, CancellationToken ct)
    {
        var department = await db.MasterDepartments.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (department is null) return ErrorStatus.NotFound;

        department.NameTh = request.NameTh.Trim();
        department.NameEn = request.NameEn.TrimToNull();
        department.IsActive = request.IsActive!.Value;
        await db.SaveChangesAsync(ct);

        return MasterDepartmentResponse.From(department);
    }

    public async Task<ServiceResult<MasterDepartmentResponse>> DeleteDepartmentAsync(Guid id, CancellationToken ct)
    {
        var department = await db.MasterDepartments.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (department is null) return ErrorStatus.NotFound;

        // ผู้ใช้ที่ถูกลบแล้วไม่นับ (query filter ตัดออกให้)
        if (await db.Users.AnyAsync(u => u.DepartmentId == id, ct)) return ErrorStatus.InUse;

        db.MasterDepartments.Remove(department);   // interceptor เปลี่ยนเป็น soft delete
        await db.SaveChangesAsync(ct);

        return MasterDepartmentResponse.From(department);
    }
}
