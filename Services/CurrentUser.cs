using System.Security.Claims;
using galaxy_api.Dtos.Common;
using galaxy_api.Interfaces;

namespace galaxy_api.Services;

// ผู้ใช้ที่เรียก API อยู่ (จาก claim ของ access token) UserId ใช้เติม created_by / updated_by ด้วย
// ไม่มี token (เช่น /auth/login หรือคำสั่ง seed) = ไม่มี UserId และไม่มีสิทธิ์
public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("sub"), out var id) ? id : null;

    public IReadOnlySet<string> Permissions =>
        accessor.HttpContext?.User.FindAll("permission").Select(c => c.Value).ToHashSet() ?? [];

    public bool IsSuperAdmin => accessor.HttpContext?.User.HasClaim("super_admin", "true") ?? false;

    public ClientInfo Client => new(
        accessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
        accessor.HttpContext?.Request.Headers.UserAgent.ToString());
}
