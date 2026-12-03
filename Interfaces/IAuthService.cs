using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;

namespace galaxy_api.Interfaces;

public interface IAuthService
{
    Task<ServiceResult<AuthResponse>> LoginAsync(LoginRequest request, ClientInfo client, CancellationToken ct);
    Task<ServiceResult<AuthResponse>> RefreshAsync(RefreshRequest request, ClientInfo client, CancellationToken ct);
    Task LogoutAsync(RefreshRequest request, CancellationToken ct);
    Task<ServiceResult<AuthResponse>> ChangePasswordAsync(ChangePasswordRequest request, ClientInfo client, CancellationToken ct);
}
