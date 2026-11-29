using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IRoleService
{
    Task<PagedResult<RoleResponse>> GetRolesAsync(RoleListRequest request, CancellationToken ct);
    Task<CreateRolesResult> CreateRoleAsync(CreateRoleItem request, CancellationToken ct);
    Task<CreateRolesResult> CreateRolesAsync(CreateRolesRequest request, CancellationToken ct);
    Task<RoleResponse?> GetRoleByIdAsync(Guid id, CancellationToken ct);
    Task<UpdateRoleResult> UpdateRoleAsync(Guid id, UpdateRoleRequest request, CancellationToken ct);
    Task<DeleteRoleStatus> DeleteRoleAsync(Guid id, CancellationToken ct);
}