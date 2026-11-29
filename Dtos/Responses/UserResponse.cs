namespace galaxy_api.Dtos.Responses;

// ไม่มี password_hash และข้อมูลการล็อกอินผิด
public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    bool IsActive,
    bool MustChangePassword,
    DateTimeOffset? LastLoginAt,
    List<UserRoleResponse> Roles);

// role ที่ผู้ใช้ถือ (เฉพาะที่ยังไม่ถูกลบ)
public record UserRoleResponse(
    Guid Id,
    string Code,
    string NameTh,
    string? NameEn,
    bool IsActive,
    bool IsSuperAdmin);
