using System.Text.Json;
using System.Diagnostics;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace galaxy_api.Controllers;

// คลาสกลางของ controller ในโปรเจกต์นี้ (คนละอย่างกับ attribute [ApiController])
// ข้อความทั้งหมดส่งเป็น "ชื่อข้อความ" แล้วแปลจาก Resources/Messages.{th,en}.resx
// resource = ชื่อเรื่อง เช่น "ROLE" จะถูกแปลแล้วใส่ลงใน {0} ของข้อความ
[ApiController]
public abstract class ApiController : ControllerBase
{
    // ตัวแปลข้อความ: เลือกภาษาตาม header Accept-Language
    private IStringLocalizer<Messages> Text =>
        HttpContext.RequestServices.GetRequiredService<IStringLocalizer<Messages>>();

    // แปลข้อความ ถ้ามี resource ให้แปลชื่อเรื่องแล้วใส่ใน {0}
    private string Translate(string key, string? resource) =>
        resource is null ? Text[key] : Text[key, Text[resource].Value];

    // ===== สำเร็จ (2xx) =====

    // 200
    protected ObjectResult Success<T>(
        T data, string message = MessageKeys.Ok, string? resource = null,
        int status = StatusCodes.Status200OK) =>
        StatusCode(status, new ApiResponse<T>(status, Translate(message, resource), null, data, null));

    // 200 รายการแบบแบ่งหน้า (มี meta)
    protected ObjectResult SuccessPaged<T>(PagedResult<T> page, string message = MessageKeys.Ok) =>
        StatusCode(StatusCodes.Status200OK, new ApiResponse<List<T>>(
            StatusCodes.Status200OK, Translate(message, null), null, page.Items, page.Meta));

    // 201
    protected ObjectResult SuccessCreated<T>(T data, string message = MessageKeys.Created, string? resource = null) =>
        Success(data, message, resource, StatusCodes.Status201Created);

    // ===== ผิดพลาด (4xx, 5xx) =====

    // code = ชนิดของปัญหา และเป็นชื่อข้อความในไฟล์คำแปลด้วย
    protected ObjectResult Fail(
        int status, string code, string? resource = null, string? description = null,
        IDictionary<string, string[]>? errors = null) =>
        StatusCode(status, new ErrorResponse(
            status, code, Translate(code, resource), description, errors,
            Activity.Current?.Id ?? HttpContext.TraceIdentifier));

    // 400
    protected ObjectResult FailBadRequest() =>
        Fail(StatusCodes.Status400BadRequest, ErrorCodes.BadRequest);

    protected ObjectResult FailValidation(IDictionary<string, string[]> errors) =>
        Fail(StatusCodes.Status400BadRequest, ErrorCodes.ValidationFailed, errors: errors);

    // ค่าใน field อ้างถึงข้อมูลที่ไม่มีอยู่ เช่น roleIds ที่ไม่พบ
    // ได้ errors: { field: ["ไม่พบบทบาท: id1, id2"] }
    protected ObjectResult FailNotFoundValues(string field, string resource, IEnumerable<object> values) =>
        FailValidation(new Dictionary<string, string[]>
        {
            [JsonNamingPolicy.CamelCase.ConvertName(field)] = [Text[MessageKeys.NotFoundValues, Text[resource].Value, string.Join(", ", values)].Value]
        });

    // 401
    protected ObjectResult FailUnauthorized() =>
        Fail(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthorized);

    // 403
    protected ObjectResult FailForbidden() =>
        Fail(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden);

    // 404
    protected ObjectResult FailNotFound(string resource) =>
        Fail(StatusCodes.Status404NotFound, ErrorCodes.NotFound, resource);

    // 409
    protected ObjectResult FailAlreadyExists(string resource, IEnumerable<string>? duplicates = null) =>
        Fail(StatusCodes.Status409Conflict, ErrorCodes.AlreadyExists, resource,
            duplicates is null ? null : Text[MessageKeys.DuplicateValues, string.Join(", ", duplicates)].Value);

    protected ObjectResult FailSystemProtected(string resource) =>
        Fail(StatusCodes.Status409Conflict, ErrorCodes.SystemProtected, resource);

    protected ObjectResult FailSuperAdminProtected(string resource) =>
        Fail(StatusCodes.Status409Conflict, ErrorCodes.SuperAdminProtected, resource);

    protected ObjectResult FailInUse(string resource) =>
        Fail(StatusCodes.Status409Conflict, ErrorCodes.InUse, resource);

    protected ObjectResult FailLastSuperAdmin(string resource) =>
        Fail(StatusCodes.Status409Conflict, ErrorCodes.LastSuperAdmin, resource);

    // 429
    protected ObjectResult FailTooManyRequests() =>
        Fail(StatusCodes.Status429TooManyRequests, ErrorCodes.TooManyRequests);

    // 500
    protected ObjectResult FailServerError() =>
        Fail(StatusCodes.Status500InternalServerError, ErrorCodes.InternalError);
}
