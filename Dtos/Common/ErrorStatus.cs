using System.Reflection;

namespace galaxy_api.Dtos.Common;

// error ทั้งหมดของ API อยู่ที่นี่ที่เดียว: code (ชื่อข้อความในไฟล์คำแปลด้วย) และ HTTP status
// เพิ่ม error ใหม่: เพิ่มบรรทัดที่นี่ + คำแปลใน Messages.th.resx และ Messages.en.resx (มี test ตรวจ)
public sealed record ErrorStatus(string Code, int Status)
{
    // 400
    public static readonly ErrorStatus BadRequest = new("BAD_REQUEST", StatusCodes.Status400BadRequest);
    public static readonly ErrorStatus ValidationFailed = new("VALIDATION_FAILED", StatusCodes.Status400BadRequest);

    // 401, 403, 423
    public static readonly ErrorStatus Unauthorized = new("UNAUTHORIZED", StatusCodes.Status401Unauthorized);
    public static readonly ErrorStatus Forbidden = new("FORBIDDEN", StatusCodes.Status403Forbidden);
    public static readonly ErrorStatus InvalidCredentials = new("INVALID_CREDENTIALS", StatusCodes.Status401Unauthorized);
    public static readonly ErrorStatus SessionExpired = new("SESSION_EXPIRED", StatusCodes.Status401Unauthorized);
    public static readonly ErrorStatus AccountLocked = new("ACCOUNT_LOCKED", StatusCodes.Status423Locked);

    // 404, 405, 415, 429
    public static readonly ErrorStatus NotFound = new("NOT_FOUND", StatusCodes.Status404NotFound);
    public static readonly ErrorStatus MethodNotAllowed = new("METHOD_NOT_ALLOWED", StatusCodes.Status405MethodNotAllowed);
    public static readonly ErrorStatus UnsupportedMediaType = new("UNSUPPORTED_MEDIA_TYPE", StatusCodes.Status415UnsupportedMediaType);
    public static readonly ErrorStatus TooManyRequests = new("TOO_MANY_REQUESTS", StatusCodes.Status429TooManyRequests);

    // 409
    public static readonly ErrorStatus AlreadyExists = new("ALREADY_EXISTS", StatusCodes.Status409Conflict);
    public static readonly ErrorStatus SystemProtected = new("SYSTEM_PROTECTED", StatusCodes.Status409Conflict);
    public static readonly ErrorStatus SuperAdminProtected = new("SUPER_ADMIN_PROTECTED", StatusCodes.Status409Conflict);
    public static readonly ErrorStatus InUse = new("IN_USE", StatusCodes.Status409Conflict);
    public static readonly ErrorStatus LastSuperAdmin = new("LAST_SUPER_ADMIN", StatusCodes.Status409Conflict);

    // 500
    public static readonly ErrorStatus InternalError = new("INTERNAL_ERROR", StatusCodes.Status500InternalServerError);

    // ทุก error ข้างบน (ใช้ใน test และ Swagger)
    public static IReadOnlyList<ErrorStatus> All { get; } = typeof(ErrorStatus)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.FieldType == typeof(ErrorStatus))
        .Select(f => (ErrorStatus)f.GetValue(null)!)
        .ToList();

    // หาจากชื่อสมาชิก เช่น "NotFound" (ใช้กับ [ApiErrors(nameof(ErrorStatus.NotFound))])
    public static ErrorStatus FromName(string name) =>
        (ErrorStatus?)typeof(ErrorStatus).GetField(name, BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
        ?? throw new ArgumentException($"No ErrorStatus named '{name}'.", nameof(name));

    // error ที่มีค่าประกอบ เช่น ค่าที่ซ้ำ: ErrorStatus.AlreadyExists.WithValues([email])
    public ServiceFailure WithValues(IEnumerable<string> values) => new(this, values.ToList());
}
