using System.Text.Json.Serialization;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using galaxy_api.Dtos.Common;

namespace galaxy_api.Dtos.Common;

// รูปแบบ response เมื่อสำเร็จ: { status, message, description?, data, meta? }
public record ApiResponse<T>(
    int Status,
    string Message,

    // ไม่มีค่า = ไม่แสดง field นี้ใน JSON
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Description,
    T? Data,

    // มีเฉพาะรายการแบบแบ่งหน้า
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    PageMeta? Meta);