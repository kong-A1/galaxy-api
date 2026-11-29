using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserResponse>> GetUsersAsync(UserListRequest request, CancellationToken ct);
    Task<UserResponse?> GetUserByIdAsync(Guid id, CancellationToken ct);
    Task<CreateUserResult> CreateUserAsync(CreateUserRequest request, CancellationToken ct);
    Task<UpdateUserResult> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct);
    Task<DeleteUserResult> DeleteUserAsync(Guid id, CancellationToken ct);
}
