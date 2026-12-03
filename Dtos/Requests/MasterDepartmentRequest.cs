using System.ComponentModel.DataAnnotations;
using galaxy_api.Resources;

namespace galaxy_api.Dtos.Requests;

// ค่าที่สร้างและแก้ไขแผนกใช้ร่วมกัน
public abstract record MasterDepartmentBody
{
    [Display(Name = MessageKeys.FieldNameTh)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(100, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string NameTh { get; init; } = "";

    [Display(Name = MessageKeys.FieldNameEn)]
    [StringLength(100, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? NameEn { get; init; }
}

public record CreateMasterDepartmentRequest : MasterDepartmentBody
{
    [Display(Name = MessageKeys.FieldCode)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(20, ErrorMessage = MessageKeys.FieldMaxLength)]
    [RegularExpression("^[a-z0-9_]+$", ErrorMessage = MessageKeys.FieldCodeFormat)]
    public string Code { get; init; } = "";
}

// แก้ไขแบบแทนที่ทั้งหมด (code แก้ไม่ได้)
public record UpdateMasterDepartmentRequest : MasterDepartmentBody
{
    [Display(Name = MessageKeys.FieldIsActive)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    public bool? IsActive { get; init; }
}

// ค้นหาและแบ่งหน้า เช่น ?q=ขาย&isActive=true&page=1&pageSize=10
public record MasterDepartmentListRequest : PageRequest
{
    [Display(Name = MessageKeys.FieldQuery)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Q { get; init; }

    [Display(Name = MessageKeys.FieldIsActive)]
    public bool? IsActive { get; init; }
}
