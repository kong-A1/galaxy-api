using galaxy_api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace galaxy_api.Data.Configurations;

public class MasterDepartmentConfiguration : IEntityTypeConfiguration<MasterDepartment>
{
    public void Configure(EntityTypeBuilder<MasterDepartment> builder)
    {
        builder.ToTable("master_departments");
        builder.ConfigureAuditable();

        builder.Property(x => x.Code).HasMaxLength(20);
        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        builder.Property(x => x.NameTh).HasMaxLength(100);
        builder.Property(x => x.NameEn).HasMaxLength(100);
        // HasSentinel(true): ให้ EF ส่ง false ไปจริงตอนเพิ่มแถว
        builder.Property(x => x.IsActive).HasDefaultValue(true).HasSentinel(true);

        // คำอธิบายตารางและคอลัมน์
        builder.ToTable(t => t.HasComment("แผนกของพนักงาน"));
        builder.Property(x => x.Code)
            .HasComment("รหัสแผนก ไม่ซ้ำ (นับเฉพาะแถวที่ยังไม่ถูกลบ)");
        builder.Property(x => x.NameTh)
            .HasComment("ชื่อแผนกภาษาไทย");
        builder.Property(x => x.NameEn)
            .HasComment("ชื่อแผนกภาษาอังกฤษ (ว่างได้)");
        builder.Property(x => x.IsActive)
            .HasComment("เปิด/ปิดแผนกชั่วคราว");
    }
}
