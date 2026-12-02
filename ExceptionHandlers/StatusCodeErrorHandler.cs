using galaxy_api.Resources;
using galaxy_api.Dtos.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace galaxy_api.ExceptionHandlers;

// error ที่ระบบตอบเองแบบไม่มี body เช่น URL ผิด (404) หรือ method ผิด (405)
// ให้มี body ในรูปแบบ ErrorResponse เหมือน error อื่น
public static class StatusCodeErrorHandler
{
    public static async Task WriteAsync(StatusCodeContext statusContext)
    {
        var context = statusContext.HttpContext;
        var errorHandling = context.RequestServices.GetRequiredService<ErrorHandling>();
        var status = context.Response.StatusCode;

        var error = status switch
        {
            StatusCodes.Status401Unauthorized => ErrorStatus.Unauthorized,
            StatusCodes.Status403Forbidden => ErrorStatus.Forbidden,
            StatusCodes.Status404NotFound => ErrorStatus.NotFound,
            StatusCodes.Status405MethodNotAllowed => ErrorStatus.MethodNotAllowed,
            StatusCodes.Status415UnsupportedMediaType => ErrorStatus.UnsupportedMediaType,
            StatusCodes.Status429TooManyRequests => ErrorStatus.TooManyRequests,
            >= 500 => ErrorStatus.InternalError,
            _ => ErrorStatus.BadRequest
        };

        // 404 จาก URL ผิดไม่รู้ว่าเรื่องอะไร ใช้ "ไม่พบข้อมูล"
        var resource = error == ErrorStatus.NotFound ? MessageKeys.Resource : null;

        // ใช้ status ที่ระบบตั้งไว้เดิม (ไม่เปลี่ยนเป็น status ของ error ที่เลือก)
        var body = errorHandling.Create(context, error, resource) with { Status = status };
        await context.Response.WriteAsJsonAsync(body);
    }
}
