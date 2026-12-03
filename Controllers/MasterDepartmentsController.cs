using galaxy_api.Authorization;
using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using galaxy_api.OpenApi;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Mvc;

namespace galaxy_api.Controllers;

[Route("master-departments")]
public class MasterDepartmentsController(IMasterDepartmentsService departmentService) : ApiController
{
    private const string Resource = MessageKeys.Department;

    [HttpGet]
    [HasPermission("department:read")]
    public async Task<ActionResult<ApiResponse<List<MasterDepartmentResponse>>>> GetDepartments(
        [FromQuery] MasterDepartmentListRequest request, CancellationToken ct)
    {
        var page = await departmentService.GetDepartmentsAsync(request, ct);
        return SuccessPaged(page);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("department:read")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound))]
    public async Task<ActionResult<ApiResponse<MasterDepartmentResponse>>> GetDepartmentById(Guid id, CancellationToken ct)
    {
        var result = await departmentService.GetDepartmentByIdAsync(id, ct);
        return Respond(result, Resource);
    }

    [HttpPost]
    [HasPermission("department:create")]
    [ApiErrors(Resource, nameof(ErrorStatus.AlreadyExists))]
    public async Task<ActionResult<ApiResponse<MasterDepartmentResponse>>> CreateDepartment(
        CreateMasterDepartmentRequest request, CancellationToken ct)
    {
        var result = await departmentService.CreateDepartmentAsync(request, ct);
        return RespondCreated(result, Resource);
    }

    [HttpPut("{id:guid}")]
    [HasPermission("department:update")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound))]
    public async Task<ActionResult<ApiResponse<MasterDepartmentResponse>>> UpdateDepartment(
        Guid id, UpdateMasterDepartmentRequest request, CancellationToken ct)
    {
        var result = await departmentService.UpdateDepartmentAsync(id, request, ct);
        return RespondUpdated(result, Resource);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("department:delete")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.InUse))]
    public async Task<ActionResult<ApiResponse<MasterDepartmentResponse>>> DeleteDepartment(Guid id, CancellationToken ct)
    {
        var result = await departmentService.DeleteDepartmentAsync(id, ct);
        return RespondDeleted(result, Resource);
    }
}
