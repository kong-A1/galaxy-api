namespace galaxy_api.Resources;

// ชื่อข้อความในไฟล์คำแปล Messages.th.resx และ Messages.en.resx (ยกเว้น error code ซึ่งอยู่ใน ErrorCodes)
// เพิ่มชื่อใหม่ที่นี่ แล้วเพิ่มคำแปลในไฟล์ .resx ทั้งสองภาษา
public static class MessageKeys
{
    // ชื่อเรื่อง ใช้ใส่ใน {0}
    public const string Resource = "RESOURCE";
    public const string Role = "ROLE";

    // สำเร็จ
    public const string Ok = "OK";
    public const string Created = "CREATED";
    public const string Updated = "UPDATED";
    public const string Deleted = "DELETED";

    // รายละเอียดเพิ่มเติม (description)
    public const string DuplicateValues = "DUPLICATE_VALUES";

    // ชื่อ field (ใช้กับ [Display])
    public const string FieldRoles = "FIELD_ROLES";
    public const string FieldCode = "FIELD_CODE";
    public const string FieldNameTh = "FIELD_NAME_TH";
    public const string FieldNameEn = "FIELD_NAME_EN";
    public const string FieldIsActive = "FIELD_IS_ACTIVE";
    public const string FieldPage = "FIELD_PAGE";
    public const string FieldPageSize = "FIELD_PAGE_SIZE";
    public const string FieldQuery = "FIELD_QUERY";

    // ข้อความ validation (ใช้กับ ErrorMessage)
    public const string FieldRequired = "FIELD_REQUIRED";
    public const string FieldMaxLength = "FIELD_MAX_LENGTH";
    public const string FieldMinItems = "FIELD_MIN_ITEMS";
    public const string FieldMaxItems = "FIELD_MAX_ITEMS";
    public const string FieldRange = "FIELD_RANGE";
    public const string FieldCodeFormat = "FIELD_CODE_FORMAT";
    public const string FieldHasEmptyItem = "FIELD_HAS_EMPTY_ITEM";
    public const string FieldInvalidFormat = "FIELD_INVALID_FORMAT";
    public const string FieldInvalidValue = "FIELD_INVALID_VALUE";
    public const string FieldBodyRequired = "FIELD_BODY_REQUIRED";
}
