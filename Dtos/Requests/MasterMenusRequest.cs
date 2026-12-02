using System.ComponentModel.DataAnnotations;
using galaxy_api.Resources;

namespace galaxy_api.Dtos.Requests;

// ค่าที่สร้างและแก้ไขเมนูใช้ร่วมกัน
public abstract record MasterMenuBody
{
    [Display(Name = MessageKeys.FieldNameTh)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string NameTh { get; init; } = "";

    [Display(Name = MessageKeys.FieldNameEn)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? NameEn { get; init; }

    // path ของหน้าจอ ไม่ส่ง = เมนูกลุ่มที่ไม่มีหน้าของตัวเอง
    [Display(Name = MessageKeys.FieldRoute)]
    [StringLength(100, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Route { get; init; }

    [Display(Name = MessageKeys.FieldIcon)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Icon { get; init; }

    [Display(Name = MessageKeys.FieldSortOrder)]
    [Range(0, 100000, ErrorMessage = MessageKeys.FieldRange)]
    public int SortOrder { get; init; }

    // ไม่ส่ง = เมนูระดับบนสุด (เมนูย่อยมีได้ 2 ระดับ)
    [Display(Name = MessageKeys.FieldParentId)]
    public Guid? ParentId { get; init; }

    // สิทธิ์ที่ต้องมีอย่างน้อย 1 อย่างจึงเห็นเมนู (ไม่ส่ง = เฉพาะผู้ดูแลสูงสุด)
    [Display(Name = MessageKeys.FieldPermissionIds)]
    [MaxLength(200, ErrorMessage = MessageKeys.FieldMaxItems)]
    public List<Guid> PermissionIds { get; init; } = [];
}

public record CreateMasterMenuRequest : MasterMenuBody
{
    [Display(Name = MessageKeys.FieldCode)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(20, ErrorMessage = MessageKeys.FieldMaxLength)]
    [RegularExpression("^[a-z0-9_]+$", ErrorMessage = MessageKeys.FieldCodeFormat)]
    public string Code { get; init; } = "";
}

// แก้ไขแบบแทนที่ทั้งหมด (code แก้ไม่ได้)
public record UpdateMasterMenuRequest : MasterMenuBody
{
    [Display(Name = MessageKeys.FieldIsActive)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    public bool? IsActive { get; init; }
}
