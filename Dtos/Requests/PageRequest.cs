using galaxy_api.Resources;
using System.ComponentModel.DataAnnotations;

namespace galaxy_api.Dtos.Requests;

// รับค่าแบ่งหน้าจาก query string เช่น ?page=2&pageSize=20
public record PageRequest
{
    [Display(Name = MessageKeys.FieldPage)]
    [Range(1, 100000, ErrorMessage = MessageKeys.FieldRange)]
    public int Page { get; init; } = 1;

    [Display(Name = MessageKeys.FieldPageSize)]
    [Range(1, 100, ErrorMessage = MessageKeys.FieldRange)]
    public int PageSize { get; init; } = 10;
}
