using System.Diagnostics;
using galaxy_api.Dtos.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace galaxy_api.ExceptionHandlers;

// รับ error ที่ไม่ได้คาดไว้จากทุก endpoint แล้วตอบ 500 ในรูปแบบ ErrorResponse
// รายละเอียดของ error เก็บใน log เท่านั้น ไม่ส่งให้ผู้เรียก (ค้นใน log ด้วย traceId)
public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    ErrorHandling errorHandling) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", traceId);

        context.Response.StatusCode = ErrorStatus.InternalError.Status;
        await context.Response.WriteAsJsonAsync(errorHandling.Create(context, ErrorStatus.InternalError), ct);

        return true;
    }
}
