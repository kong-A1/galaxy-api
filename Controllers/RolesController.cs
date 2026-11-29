using galaxy_api.Interfaces;
using Microsoft.AspNetCore.Mvc;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Dtos.Common;
namespace galaxy_api.Controllers;

[ApiController]
[Route("roles")]
public class RolesController(IRoleService roleService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<RoleResponse>>> GetRoles(CancellationToken ct)
    {
        var roles = await roleService.GetRolesAsync(ct);
        return Ok(roles);
    }

    [HttpPost]
    public async Task<ActionResult<List<RoleResponse>>> CreateRoles(CreateRolesRequest request, CancellationToken ct)
    {
        var result = await roleService.CreateRolesAsync(request, ct);

        if (result.Created.Count == 0)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Role code already exists",
                detail: $"Duplicate codes: {string.Join(", ", result.DuplicateCodes)}");
        }

        return Created("/roles", result.Created);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RoleResponse>> GetRoleById(Guid id, CancellationToken ct)
    {
        var role = await roleService.GetRoleByIdAsync(id, ct);

        if (role is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Role not found");
        }

        return Ok(role);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RoleResponse>> UpdateRole(Guid id, UpdateRoleRequest request, CancellationToken ct)
    {
        var result = await roleService.UpdateRoleAsync(id, request, ct);

        return result.Status switch
        {
            UpdateRoleStatus.Updated => Ok(result.Role),
            UpdateRoleStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Role not found"),
            UpdateRoleStatus.SystemRole => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Cannot update system role"),
            UpdateRoleStatus.CannotDisableSuperAdmin => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Cannot disable super admin role"),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteRole(Guid id, CancellationToken ct)
    {
        var status = await roleService.DeleteRoleAsync(id, ct);

        return status switch
        {
            DeleteRoleStatus.Deleted => NoContent(),
            DeleteRoleStatus.NotFound => Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Role not found"),
            DeleteRoleStatus.SystemRole => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Cannot delete system role"),
            DeleteRoleStatus.SuperAdminRole => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Cannot delete super admin role"),
            DeleteRoleStatus.HasUsers => Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Cannot delete role that has users"),
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}