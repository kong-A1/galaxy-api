using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using galaxy_api.OpenApi;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace galaxy_api.Controllers;

[Route("auth")]
[AllowAnonymous]
public class AuthController(IAuthService authService) : ApiController
{
    private const string Resource = MessageKeys.Resource;

    [HttpPost("login")]
    [ApiErrors(Resource, nameof(ErrorStatus.InvalidCredentials), nameof(ErrorStatus.AccountLocked))]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginAsync(request, Client(), ct);
        return Respond(result, Resource);
    }

    [HttpPost("refresh")]
    [ApiErrors(Resource, nameof(ErrorStatus.SessionExpired))]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var result = await authService.RefreshAsync(request, Client(), ct);
        return Respond(result, Resource);
    }

    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse<object?>>> Logout(RefreshRequest request, CancellationToken ct)
    {
        await authService.LogoutAsync(request, ct);
        return Success<object?>(null, MessageKeys.LoggedOut);
    }

    private ClientInfo Client() => new(
        HttpContext.Connection.RemoteIpAddress?.ToString(),
        Request.Headers.UserAgent.ToString());
}
