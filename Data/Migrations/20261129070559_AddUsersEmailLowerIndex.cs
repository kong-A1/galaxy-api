using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace galaxy_api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUsersEmailLowerIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // EF สร้าง index บน lower(email) ให้ไม่ได้ จึงเขียน SQL เอง
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_users_email_lower ON users (lower(email)) WHERE deleted_at IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX ux_users_email_lower;");
        }
    }
}
