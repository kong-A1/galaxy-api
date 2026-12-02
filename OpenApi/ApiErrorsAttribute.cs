namespace galaxy_api.OpenApi;

// บอก Swagger ว่า endpoint นี้ตอบ error อะไรได้บ้าง (400 validation และ 500 ใส่ให้อัตโนมัติ)
// ระบุด้วย nameof(ErrorStatus.NotFound) (attribute รับได้แค่ค่าคงที่ จึงใช้ชื่อสมาชิก compiler ตรวจให้)
// resource = ชื่อเรื่องในไฟล์คำแปล ใช้สร้างข้อความตัวอย่าง เช่น "ไม่พบบทบาท"
[AttributeUsage(AttributeTargets.Method)]
public class ApiErrorsAttribute(string resource, params string[] errorNames) : Attribute
{
    public string Resource { get; } = resource;
    public string[] ErrorNames { get; } = errorNames;
}
