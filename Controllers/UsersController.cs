using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using galaxy_api.OpenApi;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Mvc;

using galaxy_api.Authorization;

namespace galaxy_api.Controllers;

[Route("users")]
public class UsersController(IUserService userService) : ApiController
{
    // ชื่อเรื่องในไฟล์คำแปล
    private const string Resource = MessageKeys.User;

    [HttpGet]
    [HasPermission("user:read")]
    public async Task<ActionResult<ApiResponse<List<UserResponse>>>> GetUsers(
        [FromQuery] UserListRequest request, CancellationToken ct)
    {
        var page = await userService.GetUsersAsync(request, ct);
        return SuccessPaged(page);
    }

    [HttpGet("{id:guid}")]
    [HasPermission("user:read")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound))]
    public async Task<ActionResult<ApiResponse<UserResponse>>> GetUserById(Guid id, CancellationToken ct)
    {
        var result = await userService.GetUserByIdAsync(id, ct);
        return Respond(result, Resource);
    }

    [HttpPost]
    [HasPermission("user:create")]
    [ApiErrors(Resource, nameof(ErrorStatus.AlreadyExists))]
    public async Task<ActionResult<ApiResponse<UserResponse>>> CreateUser(CreateUserRequest request, CancellationToken ct)
    {
        var result = await userService.CreateUserAsync(request, ct);
        return RespondCreated(result, Resource);
    }

    [HttpPut("{id:guid}")]
    [HasPermission("user:update")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.AlreadyExists), nameof(ErrorStatus.LastSuperAdmin))]
    public async Task<ActionResult<ApiResponse<UserResponse>>> UpdateUser(Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        var result = await userService.UpdateUserAsync(id, request, ct);
        return RespondUpdated(result, Resource);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission("user:delete")]
    [ApiErrors(Resource, nameof(ErrorStatus.NotFound), nameof(ErrorStatus.LastSuperAdmin))]
    public async Task<ActionResult<ApiResponse<UserResponse>>> DeleteUser(Guid id, CancellationToken ct)
    {
        var result = await userService.DeleteUserAsync(id, ct);
        return RespondDeleted(result, Resource);
    }
}
