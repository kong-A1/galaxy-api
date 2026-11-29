using System.ComponentModel.DataAnnotations;
using galaxy_api.Resources;

namespace galaxy_api.Dtos.Requests;

// ค้นหาและแบ่งหน้า เช่น ?q=role&module=role&isActive=true
public record PermissionListRequest : PageRequest
{
    // คำค้นหา: หาใน code, nameTh, nameEn (ส่วนใดก็ได้ ไม่สนตัวพิมพ์เล็กใหญ่)
    [Display(Name = MessageKeys.FieldQuery)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Q { get; init; }

    // กลุ่มของสิทธิ์ ตรงตัว เช่น role
    [Display(Name = MessageKeys.FieldModule)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Module { get; init; }

    [Display(Name = MessageKeys.FieldIsActive)]
    public bool? IsActive { get; init; }
}

// แก้ได้เฉพาะข้อความและสถานะ ส่วน code และ module กำหนดใน seed เท่านั้น
public record UpdatePermissionRequest
{
    [Display(Name = MessageKeys.FieldNameTh)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string NameTh { get; init; } = "";

    [Display(Name = MessageKeys.FieldNameEn)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? NameEn { get; init; }

    [Display(Name = MessageKeys.FieldDescription)]
    [StringLength(255, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Description { get; init; }

    [Display(Name = MessageKeys.FieldIsActive)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    public bool? IsActive { get; init; }
}
