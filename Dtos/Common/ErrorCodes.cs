namespace galaxy_api.Dtos.Common;

// code ของ error ทั้งหมด และ status ของแต่ละ code
public static class ErrorCodes
{
    public const string BadRequest = "BAD_REQUEST";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string AlreadyExists = "ALREADY_EXISTS";
    public const string SystemProtected = "SYSTEM_PROTECTED";
    public const string SuperAdminProtected = "SUPER_ADMIN_PROTECTED";
    public const string InUse = "IN_USE";
    public const string LastSuperAdmin = "LAST_SUPER_ADMIN";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
    public const string TooManyRequests = "TOO_MANY_REQUESTS";
    public const string InternalError = "INTERNAL_ERROR";

    public static int StatusOf(string code) => code switch
    {
        BadRequest or ValidationFailed => StatusCodes.Status400BadRequest,
        Unauthorized => StatusCodes.Status401Unauthorized,
        Forbidden => StatusCodes.Status403Forbidden,
        NotFound => StatusCodes.Status404NotFound,
        AlreadyExists or SystemProtected or SuperAdminProtected or InUse or LastSuperAdmin => StatusCodes.Status409Conflict,
        MethodNotAllowed => StatusCodes.Status405MethodNotAllowed,
        UnsupportedMediaType => StatusCodes.Status415UnsupportedMediaType,
        TooManyRequests => StatusCodes.Status429TooManyRequests,
        _ => StatusCodes.Status500InternalServerError
    };
}
