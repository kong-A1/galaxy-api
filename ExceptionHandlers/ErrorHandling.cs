using System.Diagnostics;
using System.Text.Json;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;
using Microsoft.Extensions.Localization;

namespace galaxy_api.ExceptionHandlers;

// ตัวจัดการ error: สร้าง response ของ error ทุกแบบที่เดียว (แปลภาษา, traceId, errors)
// ใช้โดย controller (ApiController), GlobalExceptionHandler, StatusCodeErrorHandler และ validation 400 ใน Program.cs
public class ErrorHandling(IStringLocalizer<Messages> text)
{
    // ข้อความของ error: ถ้ามี resource ให้แปลชื่อเรื่องแล้วใส่ใน {0} เช่น "ไม่พบบทบาท"
    public ErrorResponse Create(
        HttpContext http, ErrorStatus error, string? resource = null,
        string? description = null, IDictionary<string, string[]>? errors = null) =>
        new(error.Status, error.Code, Message(error, resource), description, errors, TraceId(http));

    // จากผลของ service
    public ErrorResponse Create(HttpContext http, ServiceFailure failure, string resource)
    {
        // id ของ field ไม่พบ -> errors: { roleIds: ["ไม่พบบทบาท: id1, id2"] }
        if (failure.Field is not null)
        {
            var field = JsonNamingPolicy.CamelCase.ConvertName(failure.Field);
            var message = failure.FieldMessage is not null
                ? text[failure.FieldMessage].Value
                : text[MessageKeys.NotFoundValues, text[failure.FieldResource!].Value, string.Join(", ", failure.Values ?? [])].Value;

            return Create(http, failure.Error, errors: new Dictionary<string, string[]> { [field] = [message] });
        }

        // ค่าประกอบ เช่น ค่าที่ซ้ำ -> description
        var description = failure.Values is { Count: > 0 }
            ? text[MessageKeys.DuplicateValues, string.Join(", ", failure.Values)].Value
            : null;

        return Create(http, failure.Error, resource, description);
    }

    // error จากข้อมูลที่ส่งมาไม่ผ่านกติกา: errors = { field: [ข้อความ] }
    public ErrorResponse CreateValidation(HttpContext http, IDictionary<string, string[]> errors) =>
        Create(http, ErrorStatus.ValidationFailed, errors: errors);

    private string Message(ErrorStatus error, string? resource) =>
        resource is null ? text[error.Code] : text[error.Code, text[resource].Value];

    private static string TraceId(HttpContext http) => Activity.Current?.Id ?? http.TraceIdentifier;
}
