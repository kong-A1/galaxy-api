using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using galaxy_api.OpenApi;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Mvc;

using galaxy_api.Authorization;

namespace galaxy_api.Controllers;

// เพิ่มหรือลบ permission ผ่าน seed เท่านั้น จึงไม่มี POST และ DELETE
[Route("permissions")]
public class PermissionsController(IPermissionService permissionService) : ApiController
{
    // ชื่อเรื่องในไฟล์คำแปล
    private const string Resource = MessageKeys.Permission;

    [HttpGet]
    [HasPermission("permission:read")]
    public async Task<ActionResult<ApiResponse<List<PermissionResponse>>>> GetPermissions(
        [FromQuery] PermissionListRequest request, CancellationToken ct)
    {
        var page = await permissionService.GetPermissionsAsync(request, ct);
        return SuccessPaged(page);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("permission:read")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound))]
    public async Task<ActionResult<ApiResponse<PermissionResponse>>> GetPermissionById(Guid id, CancellationToken ct)
    {
        var result = await permissionService.GetPermissionByIdAsync(id, ct);
        return Respond(result, Resource);
    }

    [HttpPut("{id:guid}")]
    [HasPermission("permission:update")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound))]
    public async Task<ActionResult<ApiResponse<PermissionResponse>>> UpdatePermission(
        Guid id, UpdatePermissionRequest request, CancellationToken ct)
    {
        var result = await permissionService.UpdatePermissionAsync(id, request, ct);
        return RespondUpdated(result, Resource);
    }
}
