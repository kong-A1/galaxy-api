using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using galaxy_api.OpenApi;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Mvc;

namespace galaxy_api.Controllers;

[Route("users")]
public class UsersController(IUserService userService) : ApiController
{
    // ชื่อเรื่องในไฟล์คำแปล
    private const string Resource = MessageKeys.User;

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<UserResponse>>>> GetUsers(
        [FromQuery] UserListRequest request, CancellationToken ct)
    {
        var page = await userService.GetUsersAsync(request, ct);
        return SuccessPaged(page);
    }

    [HttpGet("{id:guid}")]
    [ApiErrors(Resource, ErrorCodes.NotFound)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> GetUserById(Guid id, CancellationToken ct)
    {
        var user = await userService.GetUserByIdAsync(id, ct);

        if (user is null)
        {
            return FailNotFound(Resource);
        }

        return Success(user);
    }

    [HttpPost]
    [ApiErrors(Resource, ErrorCodes.AlreadyExists)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> CreateUser(CreateUserRequest request, CancellationToken ct)
    {
        var result = await userService.CreateUserAsync(request, ct);

        return result.Status switch
        {
            CreateUserStatus.Created => SuccessCreated(result.User, MessageKeys.Created, Resource),
            CreateUserStatus.EmailExists => FailAlreadyExists(Resource, [request.Email.Trim()]),
            CreateUserStatus.RolesNotFound => FailNotFoundValues(
                nameof(request.RoleIds), MessageKeys.Role, result.MissingRoleIds!.Cast<object>()),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    [HttpPut("{id:guid}")]
    [ApiErrors(Resource, ErrorCodes.NotFound, ErrorCodes.AlreadyExists, ErrorCodes.LastSuperAdmin)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> UpdateUser(
        Guid id, UpdateUserRequest request, CancellationToken ct)
    {
        var result = await userService.UpdateUserAsync(id, request, ct);

        return result.Status switch
        {
            UpdateUserStatus.Updated => Success(result.User, MessageKeys.Updated, Resource),
            UpdateUserStatus.NotFound => FailNotFound(Resource),
            UpdateUserStatus.EmailExists => FailAlreadyExists(Resource, [request.Email.Trim()]),
            UpdateUserStatus.RolesNotFound => FailNotFoundValues(
                nameof(request.RoleIds), MessageKeys.Role, result.MissingRoleIds!.Cast<object>()),
            UpdateUserStatus.LastSuperAdmin => FailLastSuperAdmin(Resource),
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    [HttpDelete("{id:guid}")]
    [ApiErrors(Resource, ErrorCodes.NotFound, ErrorCodes.LastSuperAdmin)]
    public async Task<ActionResult<ApiResponse<UserResponse>>> DeleteUser(Guid id, CancellationToken ct)
    {
        var result = await userService.DeleteUserAsync(id, ct);

        return result.Status switch
        {
            DeleteUserStatus.Deleted => Success(result.User, MessageKeys.Deleted, Resource),
            DeleteUserStatus.NotFound => FailNotFound(Resource),
            DeleteUserStatus.LastSuperAdmin => FailLastSuperAdmin(Resource),
            _ => throw new ArgumentOutOfRangeException()
        };
    }
}
