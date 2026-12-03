using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserResponse>> GetUsersAsync(UserListRequest request, CancellationToken ct);
    Task<ServiceResult<UserResponse>> GetUserByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceResult<UserResponse>> GetMeAsync(CancellationToken ct);
    Task<ServiceResult<UserResponse>> CreateUserAsync(CreateUserRequest request, CancellationToken ct);
    Task<ServiceResult<UserResponse>> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct);
    Task<ServiceResult<UserResponse>> DeleteUserAsync(Guid id, CancellationToken ct);
}
