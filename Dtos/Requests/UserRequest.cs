using System.ComponentModel.DataAnnotations;
using galaxy_api.Resources;

namespace galaxy_api.Dtos.Requests;

// ค้นหาและแบ่งหน้า เช่น ?q=somchai&isActive=true&page=1&pageSize=10
public record UserListRequest : PageRequest
{
    // คำค้นหา: หาในชื่อและ email (ส่วนใดก็ได้ ไม่สนตัวพิมพ์เล็กใหญ่)
    [Display(Name = MessageKeys.FieldQuery)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Q { get; init; }

    // ไม่ส่ง = ทั้งหมด
    [Display(Name = MessageKeys.FieldIsActive)]
    public bool? IsActive { get; init; }

    // เฉพาะผู้ใช้ที่ถือ role นี้ / อยู่แผนกนี้ (ไม่ส่ง = ทั้งหมด, id ที่ไม่มี = ไม่พบใครเลย)
    [Display(Name = MessageKeys.FieldRoleIds)]
    public Guid? RoleId { get; init; }

    [Display(Name = MessageKeys.FieldDepartmentId)]
    public Guid? DepartmentId { get; init; }
}

public record CreateUserRequest
{
    [Display(Name = MessageKeys.FieldName)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(100, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string Name { get; init; } = "";

    [Display(Name = MessageKeys.FieldEmail)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(255, ErrorMessage = MessageKeys.FieldMaxLength)]
    [EmailAddress(ErrorMessage = MessageKeys.FieldInvalidValue)]
    public string Email { get; init; } = "";

    // ตัวเลข 9-15 หลัก ขึ้นต้นด้วย + ได้ ไม่มีขีดหรือเว้นวรรค
    [Display(Name = MessageKeys.FieldPhone)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [RegularExpression(@"^\+?[0-9]{9,15}$", ErrorMessage = MessageKeys.FieldInvalidValue)]
    public string Phone { get; init; } = "";

    [Display(Name = MessageKeys.FieldDepartmentId)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    public Guid? DepartmentId { get; init; }

    // รหัสผ่านแรก 8-16 ตัว ใช้ได้เฉพาะ A-Z a-z 0-9 และ ! @ # &
    [Display(Name = MessageKeys.FieldPassword)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(16, MinimumLength = 8, ErrorMessage = MessageKeys.FieldLengthRange)]
    [RegularExpression(@"^[A-Za-z0-9!@#&]+$", ErrorMessage = MessageKeys.FieldInvalidValue)]
    public string Password { get; init; } = "";

    // role ที่ให้ผู้ใช้ถือ (ว่างได้)
    [Display(Name = MessageKeys.FieldRoleIds)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [MaxLength(50, ErrorMessage = MessageKeys.FieldMaxItems)]
    public List<Guid> RoleIds { get; init; } = [];
}

// แทนที่ค่าที่แก้ได้ทั้งชุด (รวม role) ส่วนรหัสผ่านแก้ที่นี่ไม่ได้
public record UpdateUserRequest
{
    [Display(Name = MessageKeys.FieldName)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(100, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string Name { get; init; } = "";

    [Display(Name = MessageKeys.FieldEmail)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(255, ErrorMessage = MessageKeys.FieldMaxLength)]
    [EmailAddress(ErrorMessage = MessageKeys.FieldInvalidValue)]
    public string Email { get; init; } = "";

    // ตัวเลข 9-15 หลัก ขึ้นต้นด้วย + ได้ ไม่มีขีดหรือเว้นวรรค
    [Display(Name = MessageKeys.FieldPhone)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [RegularExpression(@"^\+?[0-9]{9,15}$", ErrorMessage = MessageKeys.FieldInvalidValue)]
    public string Phone { get; init; } = "";

    [Display(Name = MessageKeys.FieldDepartmentId)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    public Guid? DepartmentId { get; init; }

    // bool? + Required: ถ้าไม่ส่งจะได้ 400 แทนที่บัญชีจะถูกปิดเอง
    [Display(Name = MessageKeys.FieldIsActive)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    public bool? IsActive { get; init; }

    [Display(Name = MessageKeys.FieldRoleIds)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [MaxLength(50, ErrorMessage = MessageKeys.FieldMaxItems)]
    public List<Guid> RoleIds { get; init; } = [];
}
