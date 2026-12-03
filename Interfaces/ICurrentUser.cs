using galaxy_api.Dtos.Common;

namespace galaxy_api.Interfaces;

// ผู้ใช้และคำขอปัจจุบัน ให้ service อ่านเอง controller จึงไม่ต้องส่งเข้าไป
public interface ICurrentUser
{
    Guid? UserId { get; }

    // จาก claim ใน access token (ค่าเดียวกับที่ใช้ตรวจสิทธิ์)
    IReadOnlySet<string> Permissions { get; }
    bool IsSuperAdmin { get; }

    // IP และ User-Agent ของคำขอ
    ClientInfo Client { get; }
}
