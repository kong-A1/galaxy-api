namespace galaxy_api.Data.Seed;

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
        ("menu:delete", "ลบเมนู", "Delete menus")
    ];
}
