using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IPermissionService
{
    Task<PagedResult<PermissionResponse>> GetPermissionsAsync(PermissionListRequest request, CancellationToken ct);
    Task<ServiceResult<PermissionResponse>> GetPermissionByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<PermissionResponse>> UpdatePermissionAsync(Guid id, UpdatePermissionRequest request, CancellationToken ct);
}
