namespace galaxy_api.Resources;

// ชื่อข้อความในไฟล์คำแปล Messages.th.resx และ Messages.en.resx (ยกเว้นชื่อ error ซึ่งอยู่ใน ErrorStatus)
// เพิ่มชื่อใหม่ที่นี่ แล้วเพิ่มคำแปลในไฟล์ .resx ทั้งสองภาษา
public static class MessageKeys
{
    // ชื่อเรื่อง ใช้ใส่ใน {0}
    public const string Resource = "RESOURCE";
    public const string Role = "ROLE";
    public const string User = "USER";
    public const string Permission = "PERMISSION";
    public const string MasterMenu = "MASTER_MENU";
    public const string Department = "DEPARTMENT";
    public const string Password = "PASSWORD";

    // สำเร็จ
    public const string Ok = "OK";
    public const string Created = "CREATED";
    public const string Updated = "UPDATED";
    public const string Deleted = "DELETED";
    public const string LoggedOut = "LOGGED_OUT";

    // รายละเอียดเพิ่มเติม (description)
    public const string DuplicateValues = "DUPLICATE_VALUES";
    public const string NotFoundValues = "NOT_FOUND_VALUES";

    // ชื่อ field (ใช้กับ [Display])
    public const string FieldRoles = "FIELD_ROLES";
    public const string FieldCode = "FIELD_CODE";
    public const string FieldNameTh = "FIELD_NAME_TH";
    public const string FieldNameEn = "FIELD_NAME_EN";
    public const string FieldIsActive = "FIELD_IS_ACTIVE";
    public const string FieldPage = "FIELD_PAGE";
    public const string FieldPageSize = "FIELD_PAGE_SIZE";
    public const string FieldQuery = "FIELD_QUERY";
    public const string FieldName = "FIELD_NAME";
    public const string FieldEmail = "FIELD_EMAIL";
    public const string FieldPhone = "FIELD_PHONE";
    public const string FieldDepartmentId = "FIELD_DEPARTMENT_ID";
    public const string FieldPassword = "FIELD_PASSWORD";
    public const string FieldCurrentPassword = "FIELD_CURRENT_PASSWORD";
    public const string FieldNewPassword = "FIELD_NEW_PASSWORD";
    public const string CurrentPasswordIncorrect = "CURRENT_PASSWORD_INCORRECT";
    public const string PasswordSameAsCurrent = "PASSWORD_SAME_AS_CURRENT";
    public const string FieldRefreshToken = "FIELD_REFRESH_TOKEN";
    public const string FieldRoleIds = "FIELD_ROLE_IDS";
    public const string FieldModule = "FIELD_MODULE";
    public const string FieldDescription = "FIELD_DESCRIPTION";
    public const string FieldPermissionIds = "FIELD_PERMISSION_IDS";
    public const string FieldRoute = "FIELD_ROUTE";
    public const string FieldIcon = "FIELD_ICON";
    public const string FieldSortOrder = "FIELD_SORT_ORDER";
    public const string FieldParentId = "FIELD_PARENT_ID";
    public const string ParentNotTopLevel = "PARENT_NOT_TOP_LEVEL";
    public const string ParentHasChildren = "PARENT_HAS_CHILDREN";

    // ข้อความ validation (ใช้กับ ErrorMessage)
    public const string FieldRequired = "FIELD_REQUIRED";
    public const string FieldMaxLength = "FIELD_MAX_LENGTH";
    public const string FieldMinItems = "FIELD_MIN_ITEMS";
    public const string FieldMaxItems = "FIELD_MAX_ITEMS";
    public const string FieldRange = "FIELD_RANGE";
    public const string FieldLengthRange = "FIELD_LENGTH_RANGE";
    public const string FieldCodeFormat = "FIELD_CODE_FORMAT";
    public const string FieldHasEmptyItem = "FIELD_HAS_EMPTY_ITEM";
    public const string FieldInvalidFormat = "FIELD_INVALID_FORMAT";
    public const string FieldInvalidValue = "FIELD_INVALID_VALUE";
    public const string FieldBodyRequired = "FIELD_BODY_REQUIRED";
}
