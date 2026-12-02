using System.Diagnostics.CodeAnalysis;
using galaxy_api.Entities;

namespace galaxy_api.Dtos.Responses;

// เมนูหนึ่งรายการ
public record MasterMenuItem
{
    public required Guid Id { get; init; }
    public Guid? ParentId { get; init; }
    public required string Code { get; init; }
    public required string NameTh { get; init; }
    public string? NameEn { get; init; }
    public string? Route { get; init; }
    public string? Icon { get; init; }
    public required int SortOrder { get; init; }
    public required bool IsActive { get; init; }

    public static MasterMenuItem From(MasterMenu x) => new()
    {
        Id = x.Id,
        ParentId = x.ParentId,
        Code = x.Code,
        NameTh = x.NameTh,
        NameEn = x.NameEn,
        Route = x.Route,
        Icon = x.Icon,
        SortOrder = x.SortOrder,
        IsActive = x.IsActive
    };
}

// เมนูระดับบนสุดพร้อมเมนูย่อย (ใช้ใน GET /master-menus)
public record MasterMenusResponse : MasterMenuItem
{
    [SetsRequiredMembers]
    public MasterMenusResponse(MasterMenuItem item) : base(item) { }

    public List<MasterMenuItem> Children { get; init; } = [];
}

// เมนูทีละรายการ พร้อมสิทธิ์ที่ใช้ควบคุมการเห็นเมนู
public record MasterMenusDetailResponse : MasterMenuItem
{
    [SetsRequiredMembers]
    public MasterMenusDetailResponse(MasterMenuItem item) : base(item) { }

    public List<PermissionResponse> Permissions { get; init; } = [];
}