namespace galaxy_api.Entities;

public class MasterDepartment : AuditableBase
{
    public required string Code { get; set; }
    public required string NameTh { get; set; }
    public string? NameEn { get; set; }
    public bool IsActive { get; set; } = true;
}
