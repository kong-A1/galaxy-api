using System.Security.Claims;
using galaxy_api.Interfaces;

namespace galaxy_api.Services;

// ผู้ใช้ที่เรียก API อยู่ (จาก claim "sub" ของ access token) ใช้เติม created_by / updated_by
// ไม่มี token (เช่น /auth/login หรือคำสั่ง seed) = null
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("sub"), out var id) ? id : null;
}
