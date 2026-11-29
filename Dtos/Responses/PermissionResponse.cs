using galaxy_api.Entities;

namespace galaxy_api.Dtos.Responses;

public record PermissionResponse(
    Guid Id,
    string Code,
    string NameTh,
    string? NameEn,
    string Module,
    string? Description,
    bool IsActive)
{
    // ใช้ทั้งใน PermissionService และ RoleService (permission ของ role)
    public static PermissionResponse From(Permission x) =>
        new(x.Id, x.Code, x.NameTh, x.NameEn, x.Module, x.Description, x.IsActive);
}
