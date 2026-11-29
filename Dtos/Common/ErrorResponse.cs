using System.Text.Json.Serialization;

namespace galaxy_api.Dtos.Common;

// รูปแบบ response เมื่อผิดพลาด: { status, code, message, description?, errors?, traceId }
public record ErrorResponse(
    int Status,

    string Code,

    string Message,

    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Description,

    // ปัญหาราย field เช่น { "NameTh": ["กรุณากรอกชื่อภาษาไทย"] } (ใช้กับ 400 validation)
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IDictionary<string, string[]>? Errors,

    string TraceId);