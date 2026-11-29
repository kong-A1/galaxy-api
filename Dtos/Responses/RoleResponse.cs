namespace galaxy_api.Dtos.Responses;

public record RoleResponse(
    Guid Id,
    string Code,
    string NameTh,
    string? NameEn,
    bool IsActive,
    bool IsSuperAdmin,
    bool IsSystem
);