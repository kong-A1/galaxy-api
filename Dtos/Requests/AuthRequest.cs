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
