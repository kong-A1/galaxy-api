using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Requests;
using galaxy_api.OpenApi;
using galaxy_api.Resources;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace galaxy_api.Controllers;

// ข้อมูลของผู้ใช้ที่ login อยู่ (ต้อง login แต่ไม่ต้องมีสิทธิ์เฉพาะ)
[Route("me")]
public class MeController(IMasterMenusService menuService, IAuthService authService) : ApiController
{
    // เมนูที่ผู้ใช้คนนี้เห็น (ตามสิทธิ์ใน access token) เป็น tree เหมือน GET /master-menus
    [HttpGet("menus")]
    public async Task<ActionResult<ApiResponse<List<MasterMenusResponse>>>> GetMyMenus(CancellationToken ct)
    {
        var permissions = User.FindAll("permission").Select(c => c.Value).ToHashSet();
        var isSuperAdmin = User.HasClaim("super_admin", "true");

        return Success(await menuService.GetMyMenusAsync(permissions, isSuperAdmin, ct));
    }

    // เปลี่ยนรหัสผ่านของตัวเอง สำเร็จแล้ว token เดิมทุกใบ (refresh) ใช้ไม่ได้ และได้ token ชุดใหม่กลับมา
    [HttpPut("password")]
    [ApiErrors(MessageKeys.Password, nameof(ErrorStatus.AccountLocked))]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        var client = new ClientInfo(HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());
        var result = await authService.ChangePasswordAsync(request, client, ct);

        return RespondUpdated(result, MessageKeys.Password);
    }
}
