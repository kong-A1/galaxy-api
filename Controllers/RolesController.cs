using galaxy_api.Resources;
using galaxy_api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Dtos.Common;
using galaxy_api.OpenApi;
using galaxy_api.Authorization;

namespace galaxy_api.Controllers;

[Route("roles")]
public class RolesController(IRoleService roleService) : ApiController
{
    // ชื่อเรื่องในไฟล์คำแปล
    private const string Resource = MessageKeys.Role;

    [HttpGet]
    [HasPermission("role:read")]
    public async Task<ActionResult<ApiResponse<List<RoleResponse>>>> GetRoles(
        [FromQuery] RoleListRequest request, CancellationToken ct)
    {
        var page = await roleService.GetRolesAsync(request, ct);
        return SuccessPaged(page);
    }

    // สร้างทีละรายการ
    [HttpPost]
    [HasPermission("role:create")]
    [ApiErrors(Resource, nameof(ErrorStatus.AlreadyExists))]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> CreateRole(CreateRoleItem request, CancellationToken ct)
    {
        var result = await roleService.CreateRoleAsync(request, ct);
        return RespondCreated(result, Resource);
    }

    // สร้างหลายรายการพร้อมกัน (สำเร็จทั้งหมด หรือไม่บันทึกเลย)
    [HttpPost("batch")]
    [HasPermission("role:create")]
    [ApiErrors(Resource, nameof(ErrorStatus.AlreadyExists))]
    public async Task<ActionResult<ApiResponse<List<RoleResponse>>>> CreateRoles(CreateRolesRequest request, CancellationToken ct)
    {
        var result = await roleService.CreateRolesAsync(request, ct);
        return RespondCreated(result, Resource);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("role:read")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound))]
    public async Task<ActionResult<ApiResponse<RoleDetailResponse>>> GetRoleById(Guid id, CancellationToken ct)
    {
        var result = await roleService.GetRoleByIdAsync(id, ct);
        return Respond(result, Resource);
    }

    [HttpPut("{id:guid}")]
    [HasPermission("role:update")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.SystemProtected), nameof(ErrorStatus.SuperAdminProtected))]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> UpdateRole(Guid id, UpdateRoleRequest request, CancellationToken ct)
    {
        var result = await roleService.UpdateRoleAsync(id, request, ct);
        return RespondUpdated(result, Resource);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("role:delete")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.SystemProtected), nameof(ErrorStatus.SuperAdminProtected), nameof(ErrorStatus.InUse))]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> DeleteRole(Guid id, CancellationToken ct)
    {
        var result = await roleService.DeleteRoleAsync(id, ct);
        return RespondDeleted(result, Resource);
    }

    // กำหนด permission ให้ role แทนที่ทั้งชุด
    [HttpPut("{id:guid}/permissions")]
    [HasPermission("role:update")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.SystemProtected))]
    public async Task<ActionResult<ApiResponse<RoleDetailResponse>>> SetPermissions(
        Guid id, RolePermissionsRequest request, CancellationToken ct)
    {
        var result = await roleService.SetPermissionsAsync(id, request, ct);
        return RespondUpdated(result, Resource);
    }
}
