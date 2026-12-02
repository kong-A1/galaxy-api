using System.ComponentModel.DataAnnotations;

namespace galaxy_api.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; set; } = "";

    [Required]
    public string Audience { get; set; } = "";

    [Required, MinLength(32)]
    public string Key { get; set; } = "";

    [Range(1, 1440)]
    public int AccessMinutes { get; set; }

    [Range(1, 365)]
    public int RefreshDays { get; set; }

    [Range(1, 10)]
    public int MaxFailedLogins { get; set; }

    [Range(1, 1440)]
    public int LockMinutes { get; set; }
}