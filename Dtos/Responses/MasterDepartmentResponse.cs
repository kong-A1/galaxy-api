using galaxy_api.Entities;

namespace galaxy_api.Dtos.Responses;

public record MasterDepartmentResponse(Guid Id, string Code, string NameTh, string? NameEn, bool IsActive)
{
    // ใช้ทั้งใน API แผนกและแผนกของผู้ใช้
    public static MasterDepartmentResponse From(MasterDepartment x) => new(x.Id, x.Code, x.NameTh, x.NameEn, x.IsActive);
}
