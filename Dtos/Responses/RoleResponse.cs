namespace galaxy_api.Dtos.Responses;

public record RoleResponse(
    Guid Id,
    string Code,
    string NameTh,
    string? NameEn,
    string? Icon,
    bool IsActive,
    bool IsSuperAdmin,
    bool IsSystem
);