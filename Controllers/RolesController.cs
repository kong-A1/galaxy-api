using galaxy_api.Resources;
using galaxy_api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Dtos.Common;
using galaxy_api.OpenApi;
namespace galaxy_api.Controllers;

[Route("roles")]
public class RolesController(IRoleService roleService) : ApiController
{
    // ชื่อเรื่องในไฟล์คำแปล
    private const string Resource = MessageKeys.Role;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<RoleResponse>>>> GetRoles(
        [FromQuery] RoleListRequest request, CancellationToken ct)
    {
        var page = await roleService.GetRolesAsync(request, ct);
        return SuccessPaged(page);
    }

    // สร้างทีละรายการ
    [HttpPost]
    [ApiErrors(Resource, ErrorCodes.AlreadyExists)]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> CreateRole(CreateRoleItem request, CancellationToken ct)
    {
        var result = await roleService.CreateRoleAsync(request, ct);

        if (result.Created.Count == 0)
        {
            return FailAlreadyExists(Resource, result.DuplicateCodes);
        }

        return SuccessCreated(result.Created[0], MessageKeys.Created, Resource);
    }

    // สร้างหลายรายการพร้อมกัน (สำเร็จทั้งหมด หรือไม่บันทึกเลย)
    [HttpPost("batch")]
    [ApiErrors(Resource, ErrorCodes.AlreadyExists)]
    public async Task<ActionResult<ApiResponse<List<RoleResponse>>>> CreateRoles(CreateRolesRequest request, CancellationToken ct)
    {
        var result = await roleService.CreateRolesAsync(request, ct);

        if (result.Created.Count == 0)
        {
            return FailAlreadyExists(Resource, result.DuplicateCodes);
        }

        return SuccessCreated(result.Created, MessageKeys.Created, Resource);
    }

    [HttpGet("{id:guid}")]
    [ApiErrors(Resource, ErrorCodes.NotFound)]
    public async Task<ActionResult<ApiResponse<RoleDetailResponse>>> GetRoleById(Guid id, CancellationToken ct)
    {
        var role = await roleService.GetRoleByIdAsync(id, ct);

        if (role is null)
        {
            return FailNotFound(Resource);
        }

        return Success(role);
    }

    [HttpPut("{id:guid}")]
    [ApiErrors(Resource, ErrorCodes.NotFound, ErrorCodes.SystemProtected, ErrorCodes.SuperAdminProtected)]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> UpdateRole(Guid id, UpdateRoleRequest request, CancellationToken ct)
    {
        var result = await roleService.UpdateRoleAsync(id, request, ct);

        return result.Status switch
        {
            UpdateRoleStatus.Updated => Success(result.Role, MessageKeys.Updated, Resource),
            UpdateRoleStatus.NotFound => FailNotFound(Resource),
            UpdateRoleStatus.SystemRole => FailSystemProtected(Resource),
            UpdateRoleStatus.CannotDisableSuperAdmin => FailSuperAdminProtected(Resource),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    [HttpDelete("{id:guid}")]
    [ApiErrors(Resource, ErrorCodes.NotFound, ErrorCodes.SystemProtected, ErrorCodes.SuperAdminProtected, ErrorCodes.InUse)]
    public async Task<ActionResult<ApiResponse<RoleResponse>>> DeleteRole(Guid id, CancellationToken ct)
    {
        var result = await roleService.DeleteRoleAsync(id, ct);

        return result.Status switch
        {
            DeleteRoleStatus.Deleted => Success(result.Role, MessageKeys.Deleted, Resource),
            DeleteRoleStatus.NotFound => FailNotFound(Resource),
            DeleteRoleStatus.SystemRole => FailSystemProtected(Resource),
            DeleteRoleStatus.SuperAdminRole => FailSuperAdminProtected(Resource),
            DeleteRoleStatus.HasUsers => FailInUse(Resource),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    // กำหนด permission ให้ role แทนที่ทั้งชุด
    [HttpPut("{id:guid}/permissions")]
    [ApiErrors(Resource, ErrorCodes.NotFound, ErrorCodes.SystemProtected)]
    public async Task<ActionResult<ApiResponse<RoleDetailResponse>>> SetPermissions(
        Guid id, RolePermissionsRequest request, CancellationToken ct)
    {
        var result = await roleService.SetPermissionsAsync(id, request, ct);

        return result.Status switch
        {
            SetRolePermissionsStatus.Updated => Success(result.Role, MessageKeys.Updated, Resource),
            SetRolePermissionsStatus.NotFound => FailNotFound(Resource),
            SetRolePermissionsStatus.SystemRole => FailSystemProtected(Resource),
            SetRolePermissionsStatus.PermissionsNotFound => FailNotFoundValues(
                nameof(request.PermissionIds), MessageKeys.Permission, result.MissingPermissionIds!.Cast<object>()),
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
