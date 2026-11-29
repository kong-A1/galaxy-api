using galaxy_api.Dtos.Responses;

namespace galaxy_api.Dtos.Common;

public record CreateRolesResult(
    List<RoleResponse> Created,
    List<string> DuplicateCodes);

public enum UpdateRoleStatus
{
    Updated,
    NotFound,
    SystemRole,
    CannotDisableSuperAdmin
}

public record UpdateRoleResult(
    UpdateRoleStatus Status,
    RoleResponse? Role = null);

public enum DeleteRoleStatus
{
    Deleted,
    NotFound,
    SystemRole,
    SuperAdminRole,
    HasUsers
}

// Role = ข้อมูลก่อนลบ (มีเฉพาะเมื่อลบสำเร็จ)
public record DeleteRoleResult(
    DeleteRoleStatus Status,
    RoleResponse? Role = null);

public enum SetRolePermissionsStatus
{
    Updated,
    NotFound,
    SystemRole,
    PermissionsNotFound
}

public record SetRolePermissionsResult(
    SetRolePermissionsStatus Status,
    RoleDetailResponse? Role = null,
    List<Guid>? MissingPermissionIds = null);
