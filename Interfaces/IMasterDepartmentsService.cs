using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IMasterDepartmentsService
{
    Task<PagedResult<MasterDepartmentResponse>> GetDepartmentsAsync(MasterDepartmentListRequest request, CancellationToken ct);
    Task<ServiceResult<MasterDepartmentResponse>> GetDepartmentByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<MasterDepartmentResponse>> CreateDepartmentAsync(CreateMasterDepartmentRequest request, CancellationToken ct);
    Task<ServiceResult<MasterDepartmentResponse>> UpdateDepartmentAsync(Guid id, UpdateMasterDepartmentRequest request, CancellationToken ct);
    Task<ServiceResult<MasterDepartmentResponse>> DeleteDepartmentAsync(Guid id, CancellationToken ct);
}
