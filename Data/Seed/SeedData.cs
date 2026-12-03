namespace galaxy_api.Data.Seed;

// เมนูตั้งต้น: ParentCode ว่าง = เมนูระดับบนสุด, PermissionCodes ต้องอยู่ใน SeedData.Permissions
public record SeedMenu(
    string Code,
    string? ParentCode,
    string NameTh,
    string? NameEn,
    string? Route,
    string? Icon,
    int SortOrder,
    string[] PermissionCodes);

// ข้อมูลตั้งต้นที่ทุกฐานต้องมี ใส่ด้วยคำสั่ง seed (ดู DatabaseSeeder)
// id ให้ฐานสร้างเอง แต่ละแถวหาด้วย email หรือ code
// เพิ่มข้อมูลที่นี่ได้ แถวที่มีอยู่แล้วจะไม่ถูกแก้
public static class SeedData
{
    // ผู้ใช้ที่แทน "ระบบ" ใน created_by / updated_by ล็อกอินไม่ได้
    public const string SystemUserEmail = "system@galaxy.local";
    public const string SystemUserName = "System";

    public const string SuperAdminRoleCode = "superadmin";
    public const string SuperAdminRoleNameTh = "ผู้ดูแลระบบสูงสุด";
    public const string SuperAdminRoleNameEn = "Super Admin";
    public const string SuperAdminRoleIcon = "IconShieldCog";

    // (code, ชื่อไทย, ชื่ออังกฤษ) module = ส่วนหน้าของ code เช่น "role"
    public static readonly (string Code, string NameTh, string NameEn)[] Permissions =
    [
        ("role:read", "ดูบทบาท", "View roles"),
        ("role:create", "สร้างบทบาท", "Create roles"),
        ("role:update", "แก้ไขบทบาท", "Update roles"),
        ("role:delete", "ลบบทบาท", "Delete roles"),
        ("user:read", "ดูผู้ใช้", "View users"),
        ("user:create", "สร้างผู้ใช้", "Create users"),
        ("user:update", "แก้ไขผู้ใช้", "Update users"),
        ("user:delete", "ลบผู้ใช้", "Delete users"),
        ("permission:read", "ดูสิทธิ์", "View permissions"),
        ("permission:update", "แก้ไขสิทธิ์", "Update permissions"),
        ("menu:read", "ดูเมนู", "View menus"),
        ("menu:create", "สร้างเมนู", "Create menus"),
        ("menu:update", "แก้ไขเมนู", "Update menus"),
        ("menu:delete", "ลบเมนู", "Delete menus"),
        ("department:read", "ดูแผนก", "View departments"),
        ("department:create", "สร้างแผนก", "Create departments"),
        ("department:update", "แก้ไขแผนก", "Update departments"),
        ("department:delete", "ลบแผนก", "Delete departments")
    ];

    // แผนกเริ่มต้น (code, ชื่อไทย, ชื่ออังกฤษ)
    public static readonly (string Code, string NameTh, string NameEn)[] Departments =
    [
        ("it", "เทคโนโลยีสารสนเทศ", "Information Technology"),
        ("marketing", "การตลาด", "Marketing"),
        ("sales", "ฝ่ายขาย", "Sales"),
        ("customer_service", "บริการลูกค้า", "Customer Service")
    ];

    // เรียงเมนูแม่ไว้ก่อนเมนูย่อย (ซ้อนได้ 2 ระดับ) route = ชื่อ route ของหน้าใน CMS ใส่เฉพาะเมนูที่มีหน้าแล้ว
    // เมนูแม่ไม่ผูกสิทธิ์ จะแสดงเมื่อมีเมนูย่อยที่เห็น
    public static readonly SeedMenu[] Menus =
    [
        new("user_settings", null, "ตั้งค่าผู้ใช้งาน", "User Settings", null, "IconUserCog", 1, []),
        new("roles", "user_settings", "บทบาท", "Roles", "apps-admin-user-settings-roles", "IconDialpad", 1, ["role:read"]),
        new("users", "user_settings", "ผู้ใช้", "Users", "apps-admin-user-settings-users", "IconUserCog", 2, ["user:read"])
    ];
}
