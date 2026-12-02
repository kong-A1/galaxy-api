using galaxy_api.Dtos.Common;
using galaxy_api.ExceptionHandlers;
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

    // ตัวจัดการ error: สร้าง response ของ error
    private ErrorHandling Errors =>
        HttpContext.RequestServices.GetRequiredService<ErrorHandling>();

    // แปลข้อความ ถ้ามี resource ให้แปลชื่อเรื่องแล้วใส่ใน {0}
    private string Translate(string key, string? resource) =>
        resource is null ? Text[key] : Text[key, Text[resource].Value];

    // ===== สำเร็จ (2xx) =====

    // 200 (หรือ status อื่นของความสำเร็จ เช่น 201)
    protected ObjectResult Success<T>(
        T data, string message = MessageKeys.Ok, string? resource = null,
        int status = StatusCodes.Status200OK) =>
        StatusCode(status, new ApiResponse<T>(status, Translate(message, resource), null, data, null));

    // 200 รายการแบบแบ่งหน้า (มี meta)
    protected ObjectResult SuccessPaged<T>(PagedResult<T> page, string message = MessageKeys.Ok) =>
        StatusCode(StatusCodes.Status200OK, new ApiResponse<List<T>>(
            StatusCodes.Status200OK, Translate(message, null), null, page.Items, page.Meta));

    // ===== ผิดพลาด (4xx, 5xx) =====

    // ตอบ error ตามที่ระบุ เช่น Fail(ErrorStatus.Forbidden) (status ได้จาก ErrorStatus)
    protected ObjectResult Fail(ErrorStatus error, string? resource = null) =>
        StatusCode(error.Status, Errors.Create(HttpContext, error, resource));

    // ===== แปลงผลลัพธ์ของ service =====
    // สำเร็จ -> ตอบข้อมูล / ไม่สำเร็จ -> ตอบ error ที่ service ส่งมา (ErrorHandling สร้างให้ status มาจาก ErrorStatus)

    // ดึงข้อมูล: 200
    protected ObjectResult Respond<T>(ServiceResult<T> result, string resource) =>
        RespondCore(result, resource, MessageKeys.Ok, StatusCodes.Status200OK);

    // สร้างสำเร็จ: 201
    protected ObjectResult RespondCreated<T>(ServiceResult<T> result, string resource) =>
        RespondCore(result, resource, MessageKeys.Created, StatusCodes.Status201Created);

    // แก้ไขสำเร็จ: 200
    protected ObjectResult RespondUpdated<T>(ServiceResult<T> result, string resource) =>
        RespondCore(result, resource, MessageKeys.Updated, StatusCodes.Status200OK);

    // ลบสำเร็จ: 200 (data = ข้อมูลที่ถูกลบ)
    protected ObjectResult RespondDeleted<T>(ServiceResult<T> result, string resource) =>
        RespondCore(result, resource, MessageKeys.Deleted, StatusCodes.Status200OK);

    private ObjectResult RespondCore<T>(ServiceResult<T> result, string resource, string message, int status) =>
        result.IsSuccess
            ? Success(result.Data, message, resource, status)
            : StatusCode(result.Failure!.Error.Status, Errors.Create(HttpContext, result.Failure, resource));
}
