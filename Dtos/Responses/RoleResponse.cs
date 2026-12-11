namespace galaxy_api.Dtos.Responses;

public record RoleResponse(
    Guid Id,
    string Code,
    string NameTh,
    string? NameEn,
    string? Icon,
    bool IsActive,
    bool IsSuperAdmin,
    bool IsSystem,
    int ActiveUserCount,     // ผู้ใช้ที่ยังไม่ถูกลบ ถือ role นี้ และเปิดใช้งานอยู่
    int InactiveUserCount    // ผู้ใช้ที่ยังไม่ถูกลบ ถือ role นี้ แต่ปิดใช้งาน
);