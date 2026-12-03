namespace galaxy_api.Entities;

public class User : AuditableBase
{
    public required string Name { get; set; }
    // ลำดับ property = ลำดับคอลัมน์ในตาราง
    public string? Phone { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    // phone และ departmentId บังคับที่ API (สร้าง/แก้ผู้ใช้) ฐานยอมว่างสำหรับผู้ใช้ระบบและผู้ดูแลคนแรก
    public Guid? DepartmentId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LastLoginAt { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockedUntil { get; set; }
    public DateTimeOffset? PasswordChangedAt { get; set; }
    public bool MustChangePassword { get; set; }
}