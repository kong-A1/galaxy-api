using galaxy_api.Dtos.Responses;

namespace galaxy_api.Dtos.Common;

public enum CreateUserStatus
{
    Created,
    EmailExists,
    RolesNotFound
}

public record CreateUserResult(
    CreateUserStatus Status,
    UserResponse? User = null,
    List<Guid>? MissingRoleIds = null);

public enum UpdateUserStatus
{
    Updated,
    NotFound,
    EmailExists,
    RolesNotFound,
    LastSuperAdmin
}

public record UpdateUserResult(
    UpdateUserStatus Status,
    UserResponse? User = null,
    List<Guid>? MissingRoleIds = null);

public enum DeleteUserStatus
{
    Deleted,
    NotFound,
    LastSuperAdmin
}

// User = ข้อมูลก่อนลบ (มีเฉพาะเมื่อลบสำเร็จ)
public record DeleteUserResult(
    DeleteUserStatus Status,
    UserResponse? User = null);
