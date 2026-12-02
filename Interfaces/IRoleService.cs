using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IRoleService
{
    Task<PagedResult<RoleResponse>> GetRolesAsync(RoleListRequest request, CancellationToken ct);
    Task<ServiceResult<RoleResponse>> CreateRoleAsync(CreateRoleItem request, CancellationToken ct);
    Task<ServiceResult<List<RoleResponse>>> CreateRolesAsync(CreateRolesRequest request, CancellationToken ct);
    Task<ServiceResult<RoleDetailResponse>> GetRoleByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<RoleDetailResponse>> SetPermissionsAsync(Guid id, RolePermissionsRequest request, CancellationToken ct);
    Task<ServiceResult<RoleResponse>> UpdateRoleAsync(Guid id, UpdateRoleRequest request, CancellationToken ct);
    Task<ServiceResult<RoleResponse>> DeleteRoleAsync(Guid id, CancellationToken ct);
}