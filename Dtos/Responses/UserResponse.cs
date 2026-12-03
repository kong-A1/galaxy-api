namespace galaxy_api.Dtos.Responses;

// ไม่มี password_hash และข้อมูลการล็อกอินผิด
public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    string? Phone,
    bool IsActive,
    bool MustChangePassword,
    DateTimeOffset? LastLoginAt,
    MasterDepartmentResponse? Department,
    List<UserRoleResponse> Roles);

// role ที่ผู้ใช้ถือ (เฉพาะที่ยังไม่ถูกลบ)
public record UserRoleResponse(
    Guid Id,
    string Code,
    string NameTh,
    string? NameEn,
    string? Icon,
    bool IsActive,
    bool IsSuperAdmin);
