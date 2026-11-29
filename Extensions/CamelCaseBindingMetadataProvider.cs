using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace galaxy_api.Extensions;

// ใช้ชื่อแบบ camelCase (ตัวเล็กนำ) ให้ตรงกับ JSON ทั้งระบบ:
// - ชื่อ query ใน Swagger เช่น q, isActive, page, pageSize (ส่งตัวใหญ่ก็ยังรับได้)
// - ชื่อใน errors ของ 400 เช่น nameTh, roles[0].code
public class CamelCaseBindingMetadataProvider : IBindingMetadataProvider
{
    public void CreateBindingMetadata(BindingMetadataProviderContext context)
    {
        // ใช้เฉพาะ property ของ DTO ไม่อย่างนั้น property ของ controller (เช่น HttpContext) จะถูกนำไป bind
        if (context.Key.MetadataKind == ModelMetadataKind.Property &&
            context.Key.ContainerType?.Namespace?.StartsWith("galaxy_api.Dtos", StringComparison.Ordinal) == true &&
            context.BindingMetadata.BinderModelName is null &&
            context.Key.Name is { } name)
        {
            context.BindingMetadata.BinderModelName = JsonNamingPolicy.CamelCase.ConvertName(name);
        }
    }
}
