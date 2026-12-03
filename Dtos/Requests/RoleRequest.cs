using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using galaxy_api.Resources;
using Microsoft.Extensions.Localization;

namespace galaxy_api.Dtos.Requests;

// ข้อความ (ErrorMessage) และชื่อ field (Display) เป็นชื่อข้อความใน Resources/Messages.*.resx

// ทั้งคำขอ
public record CreateRolesRequest : IValidatableObject
{
    [Display(Name = MessageKeys.FieldRoles)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [MinLength(1, ErrorMessage = MessageKeys.FieldMinItems)]
    [MaxLength(50, ErrorMessage = MessageKeys.FieldMaxItems)]
    public List<CreateRoleItem> Roles { get; init; } = [];

    // ชื่อ field ใน errors ต้องเป็น camelCase เหมือน error อื่น
    private static readonly string RolesField = JsonNamingPolicy.CamelCase.ConvertName(nameof(Roles));

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var text = context.GetRequiredService<IStringLocalizer<Messages>>();

        if (Roles.Any(x => x is null))
        {
            yield return new ValidationResult(
                text[MessageKeys.FieldHasEmptyItem, text[MessageKeys.FieldRoles].Value], [RolesField]);
            yield break;
        }

        var repeated = Roles
            .GroupBy(x => x.Code)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        if (repeated.Count > 0)
        {
            yield return new ValidationResult(
                text[MessageKeys.DuplicateValues, string.Join(", ", repeated)], [RolesField]);
        }
    }
}

// หนึ่งรายการในลิสต์
public record CreateRoleItem
{
    [Display(Name = MessageKeys.FieldCode)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(20, ErrorMessage = MessageKeys.FieldMaxLength)]
    [RegularExpression("^[a-z0-9_]+$", ErrorMessage = MessageKeys.FieldCodeFormat)]
    public string Code { get; init; } = "";

    [Display(Name = MessageKeys.FieldNameTh)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string NameTh { get; init; } = "";

    [Display(Name = MessageKeys.FieldNameEn)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? NameEn { get; init; }

    [Display(Name = MessageKeys.FieldIcon)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Icon { get; init; }
}

public record UpdateRoleRequest
{
    [Display(Name = MessageKeys.FieldNameTh)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string NameTh { get; init; } = "";

    [Display(Name = MessageKeys.FieldNameEn)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? NameEn { get; init; }

    [Display(Name = MessageKeys.FieldIcon)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Icon { get; init; }

    [Display(Name = MessageKeys.FieldIsActive)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    public bool? IsActive { get; init; }
}

// ค้นหาและแบ่งหน้า เช่น ?q=ขาย&isActive=true&page=1&pageSize=10
public record RoleListRequest : PageRequest
{
    // คำค้นหา: หาใน code, nameTh, nameEn (ส่วนใดก็ได้ ไม่สนตัวพิมพ์เล็กใหญ่)
    [Display(Name = MessageKeys.FieldQuery)]
    [StringLength(50, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string? Q { get; init; }

    // ไม่ส่ง = ทั้งหมด
    [Display(Name = MessageKeys.FieldIsActive)]
    public bool? IsActive { get; init; }
}

// กำหนด permission ให้ role แทนที่ทั้งชุด
public record RolePermissionsRequest
{
    [Display(Name = MessageKeys.FieldPermissionIds)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [MaxLength(200, ErrorMessage = MessageKeys.FieldMaxItems)]
    public List<Guid> PermissionIds { get; init; } = [];
}
