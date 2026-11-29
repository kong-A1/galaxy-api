namespace galaxy_api.OpenApi;

// บอก Swagger ว่า endpoint นี้ตอบ error อะไรได้บ้าง (400 validation และ 500 ใส่ให้อัตโนมัติ)
// resource = ชื่อเรื่องในไฟล์คำแปล ใช้สร้างข้อความตัวอย่าง เช่น "ไม่พบบทบาท"
[AttributeUsage(AttributeTargets.Method)]
public class ApiErrorsAttribute(string resource, params string[] codes) : Attribute
{
    public string Resource { get; } = resource;
    public string[] Codes { get; } = codes;
}
