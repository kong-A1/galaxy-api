using System.ComponentModel.DataAnnotations;
using galaxy_api.Resources;

namespace galaxy_api.Dtos.Requests;

public record RefreshRequest
{
    [Display(Name = MessageKeys.FieldRefreshToken)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(200, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string RefreshToken { get; init; } = "";
}

public record ChangePasswordRequest
{
    [Display(Name = MessageKeys.FieldCurrentPassword)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(128, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string CurrentPassword { get; init; } = "";

    // กฎเดียวกับรหัสผ่านตอนสร้างผู้ใช้
    [Display(Name = MessageKeys.FieldNewPassword)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(16, MinimumLength = 8, ErrorMessage = MessageKeys.FieldLengthRange)]
    [RegularExpression(@"^[A-Za-z0-9!@#&]+$", ErrorMessage = MessageKeys.FieldInvalidValue)]
    public string NewPassword { get; init; } = "";
}

public record LoginRequest
{
    [Display(Name = MessageKeys.FieldEmail)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(255, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string Email { get; init; } = "";

    [Display(Name = MessageKeys.FieldPassword)]
    [Required(ErrorMessage = MessageKeys.FieldRequired)]
    [StringLength(128, ErrorMessage = MessageKeys.FieldMaxLength)]
    public string Password { get; init; } = "";
}
