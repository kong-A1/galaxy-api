using System.Diagnostics;
using galaxy_api.Dtos.Common;
using galaxy_api.Resources;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Localization;

namespace galaxy_api.ExceptionHandlers;

// error ที่ระบบตอบเองแบบไม่มี body เช่น URL ผิด (404) หรือ method ผิด (405)
// ให้มี body ในรูปแบบ ErrorResponse เหมือน error อื่น
public static class StatusCodeErrorHandler
{
    public static async Task WriteAsync(StatusCodeContext statusContext)
    {
        var context = statusContext.HttpContext;
        var status = context.Response.StatusCode;
        var text = context.RequestServices.GetRequiredService<IStringLocalizer<Messages>>();

        var (code, message) = status switch
        {
            StatusCodes.Status401Unauthorized => (ErrorCodes.Unauthorized, text[ErrorCodes.Unauthorized].Value),
            StatusCodes.Status403Forbidden => (ErrorCodes.Forbidden, text[ErrorCodes.Forbidden].Value),
            StatusCodes.Status404NotFound => (ErrorCodes.NotFound, text[ErrorCodes.NotFound, text[MessageKeys.Resource].Value].Value),
            StatusCodes.Status405MethodNotAllowed => (ErrorCodes.MethodNotAllowed, text[ErrorCodes.MethodNotAllowed].Value),
            StatusCodes.Status415UnsupportedMediaType => (ErrorCodes.UnsupportedMediaType, text[ErrorCodes.UnsupportedMediaType].Value),
            StatusCodes.Status429TooManyRequests => (ErrorCodes.TooManyRequests, text[ErrorCodes.TooManyRequests].Value),
            >= 500 => (ErrorCodes.InternalError, text[ErrorCodes.InternalError].Value),
            _ => (ErrorCodes.BadRequest, text[ErrorCodes.BadRequest].Value)
        };

        await context.Response.WriteAsJsonAsync(new ErrorResponse(
            status, code, message, null, null,
            Activity.Current?.Id ?? context.TraceIdentifier));
    }
}
