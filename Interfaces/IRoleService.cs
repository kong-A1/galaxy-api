using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IRoleService
{
    Task<PagedResult<RoleResponse>> GetRolesAsync(RoleListRequest request, CancellationToken ct);
    Task<CreateRolesResult> CreateRoleAsync(CreateRoleItem request, CancellationToken ct);
    Task<CreateRolesResult> CreateRolesAsync(CreateRolesRequest request, CancellationToken ct);
    Task<RoleDetailResponse?> GetRoleByIdAsync(Guid id, CancellationToken ct);
    Task<SetRolePermissionsResult> SetPermissionsAsync(Guid id, RolePermissionsRequest request, CancellationToken ct);
    Task<UpdateRoleResult> UpdateRoleAsync(Guid id, UpdateRoleRequest request, CancellationToken ct);
    Task<DeleteRoleResult> DeleteRoleAsync(Guid id, CancellationToken ct);
}