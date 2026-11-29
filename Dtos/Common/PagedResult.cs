namespace galaxy_api.Dtos.Common;

// ข้อมูลการแบ่งหน้า: total = จำนวนทั้งหมด ไม่ใช่จำนวนในหน้านี้
public record PageMeta(int Page, int PageSize, int Total);

// ผลลัพธ์ที่ service ส่งกลับเมื่อดึงรายการแบบแบ่งหน้า
public record PagedResult<T>(List<T> Items, PageMeta Meta);
