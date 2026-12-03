using galaxy_api.Dtos.Common;
using galaxy_api.Dtos.Responses;
using galaxy_api.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace galaxy_api.Controllers;

// ข้อมูลของผู้ใช้ที่ login อยู่ (ต้อง login แต่ไม่ต้องมีสิทธิ์เฉพาะ)
[Route("me")]
public class MeController(IMasterMenusService menuService) : ApiController
{
    // เมนูที่ผู้ใช้คนนี้เห็น (ตามสิทธิ์ใน access token) เป็น tree เหมือน GET /master-menus
    [HttpGet("menus")]
    public async Task<ActionResult<ApiResponse<List<MasterMenusResponse>>>> GetMyMenus(CancellationToken ct)
    {
        var permissions = User.FindAll("permission").Select(c => c.Value).ToHashSet();
        var isSuperAdmin = User.HasClaim("super_admin", "true");

        return Success(await menuService.GetMyMenusAsync(permissions, isSuperAdmin, ct));
    }
}
