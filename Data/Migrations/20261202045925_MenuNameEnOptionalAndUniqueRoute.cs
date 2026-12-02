using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace galaxy_api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MenuNameEnOptionalAndUniqueRoute : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "route",
                table: "master_menus",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "path ของหน้าจอที่เมนูนี้เปิด ไม่ซ้ำ (นับเฉพาะเมนูที่ยังไม่ถูกลบ) ว่างได้เมื่อเป็นเมนูกลุ่มที่ไม่มีหน้าของตัวเอง",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "path ของหน้าจอที่เมนูนี้เปิด ว่างได้เมื่อเป็นเมนูกลุ่มที่ไม่มีหน้าของตัวเอง");

            migrationBuilder.AlterColumn<string>(
                name: "name_en",
                table: "master_menus",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                comment: "ชื่อเมนูภาษาอังกฤษ (ว่างได้)",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldComment: "ชื่อเมนูภาษาอังกฤษ");

            migrationBuilder.CreateIndex(
                name: "ix_master_menus_route",
                table: "master_menus",
                column: "route",
                unique: true,
                filter: "deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_master_menus_route",
                table: "master_menus");

            migrationBuilder.AlterColumn<string>(
                name: "route",
                table: "master_menus",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                comment: "path ของหน้าจอที่เมนูนี้เปิด ว่างได้เมื่อเป็นเมนูกลุ่มที่ไม่มีหน้าของตัวเอง",
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100,
                oldNullable: true,
                oldComment: "path ของหน้าจอที่เมนูนี้เปิด ไม่ซ้ำ (นับเฉพาะเมนูที่ยังไม่ถูกลบ) ว่างได้เมื่อเป็นเมนูกลุ่มที่ไม่มีหน้าของตัวเอง");

            migrationBuilder.AlterColumn<string>(
                name: "name_en",
                table: "master_menus",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                comment: "ชื่อเมนูภาษาอังกฤษ",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true,
                oldComment: "ชื่อเมนูภาษาอังกฤษ (ว่างได้)");
        }
    }
}
