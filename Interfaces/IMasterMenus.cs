using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IMasterMenusService
{
    Task<List<MasterMenusResponse>> GetMenusAsync(CancellationToken ct);
    Task<List<MasterMenusResponse>> GetMyMenusAsync(IReadOnlySet<string> permissions, bool isSuperAdmin, CancellationToken ct);
    Task<ServiceResult<MasterMenusDetailResponse>> GetMenuByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<MasterMenusDetailResponse>> CreateMenuAsync(CreateMasterMenuRequest request, CancellationToken ct);
    Task<ServiceResult<MasterMenusDetailResponse>> UpdateMenuAsync(Guid id, UpdateMasterMenuRequest request, CancellationToken ct);
    Task<ServiceResult<MasterMenuItem>> DeleteMenuAsync(Guid id, CancellationToken ct);
}
