using System.Diagnostics;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Localization;

namespace galaxy_api.ExceptionHandlers;

// รับ error ที่ไม่ได้คาดไว้จากทุก endpoint แล้วตอบ 500 ในรูปแบบ ErrorResponse
// รายละเอียดของ error เก็บใน log เท่านั้น ไม่ส่งให้ผู้เรียก (ค้นใน log ด้วย traceId)
public class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IStringLocalizer<Messages> text) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        logger.LogError(exception, "Unhandled exception. TraceId: {TraceId}", traceId);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new ErrorResponse(
            StatusCodes.Status500InternalServerError,
            ErrorCodes.InternalError,
            text[ErrorCodes.InternalError],
            null,
            null,
            traceId), ct);

        return true;
    }
}
