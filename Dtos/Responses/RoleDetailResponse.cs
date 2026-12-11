namespace galaxy_api.Dtos.Responses;

// role ทีละรายการ พร้อม permission ที่ role นี้ได้รับ
public record RoleDetailResponse(
    Guid Id,
    string Code,
    string NameTh,
    string? NameEn,
    string? Icon,
    bool IsActive,
    bool IsSuperAdmin,
    bool IsSystem,
    int ActiveUserCount,
    int InactiveUserCount,
    List<PermissionResponse> Permissions);
