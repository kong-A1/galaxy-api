using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace galaxy_api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสสิทธิ์ (UUID)"),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "รหัสสิทธิ์รูปแบบ resource:action เช่น member:read ใช้ในโค้ดตรวจสิทธิ์ ไม่ซ้ำ"),
                    name_th = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "ชื่อสิทธิ์ที่แสดงบนหน้าจอจัดการ role"),
                    name_en = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "ชื่อสิทธิ์ในภาษาอังกฤษ"),
                    module = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "กลุ่มของสิทธิ์ ใช้จัดหมวดบนหน้าจอจัดการ role"),
                    description = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true, comment: "คำอธิบายว่าสิทธิ์นี้ทำอะไรได้บ้าง"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "ปิดสิทธิ์ชั่วคราวโดยไม่ต้องลบ FALSE = ไม่มีผลกับทุก role"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่สิทธิ์นี้ถูกซิงก์เข้าฐานข้อมูลครั้งแรก (UTC)"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่แก้ไขล่าสุด (UTC)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permissions", x => x.id);
                },
                comment: "รายการสิทธิ์ในระบบ");

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสบันทึก audit (UUID)"),
                    actor_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "ประเภทผู้กระทำ: user = ผู้ใช้ในระบบ, system = ระบบ, platform = ค่าจากแบบเดิม (รอทบทวน)"),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่ทำรายการ (FK users.id)"),
                    platform_actor_id = table.Column<Guid>(type: "uuid", nullable: true, comment: "คอลัมน์จากแบบเดิมที่มีฐานกลาง ไม่มี FK (รอทบทวน)"),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "ชื่อการกระทำ"),
                    entity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "ประเภทข้อมูลที่ถูกกระทำ เช่น role, user, menu"),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: true, comment: "รหัสของข้อมูลที่ถูกกระทำ"),
                    old_values = table.Column<string>(type: "jsonb", nullable: true, comment: "ค่าก่อนเปลี่ยน"),
                    new_values = table.Column<string>(type: "jsonb", nullable: true, comment: "ค่าหลังเปลี่ยน"),
                    ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true, comment: "IP ของผู้กระทำ"),
                    user_agent = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true, comment: "User-Agent ของผู้กระทำ"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่เกิดเหตุการณ์ (UTC)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_logs", x => x.id);
                    table.CheckConstraint("ck_audit_logs_actor_type", "actor_type IN ('user','system','platform')");
                },
                comment: "ประวัติการกระทำในระบบ");

            migrationBuilder.CreateTable(
                name: "master_departments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสของแถว (UUID)"),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "รหัสแผนก ไม่ซ้ำ (นับเฉพาะแถวที่ยังไม่ถูกลบ)"),
                    name_th = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "ชื่อแผนกภาษาไทย"),
                    name_en = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "ชื่อแผนกภาษาอังกฤษ (ว่างได้)"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "เปิด/ปิดแผนกชั่วคราว"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่สร้างแถวนี้ (ว่างได้สำหรับข้อมูลที่ระบบสร้าง)"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่แก้ไขแถวนี้ล่าสุด"),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่ลบแถวนี้ (soft delete)"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่สร้างแถว (เก็บเป็น UTC)"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่แก้ไขล่าสุด (UTC)"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ลบแบบ soft delete ว่าง = ยังใช้งานอยู่")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_master_departments", x => x.id);
                },
                comment: "แผนกของพนักงาน");

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสของแถว (UUID)"),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "ชื่อ-นามสกุลของพนักงานที่แสดงในระบบ"),
                    phone = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true, comment: "เบอร์โทรศัพท์ ตัวเลข 9-15 หลัก ขึ้นต้นด้วย + ได้ (ว่างได้)"),
                    email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false, comment: "อีเมลที่ใช้ล็อกอิน ไม่ซ้ำ (นับเฉพาะผู้ใช้ที่ยังไม่ถูกลบ ไม่แยกตัวพิมพ์เล็ก/ใหญ่)"),
                    password_hash = table.Column<string>(type: "text", nullable: false, comment: "รหัสผ่านที่ผ่านการ hash แล้ว (เช่น Argon2id/bcrypt) ห้ามเก็บรหัสผ่านจริง"),
                    department_id = table.Column<Guid>(type: "uuid", nullable: true, comment: "แผนกที่ผู้ใช้สังกัด (FK master_departments.id)"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "เปิด/ปิดบัญชีชั่วคราว FALSE = ล็อกอินไม่ได้ (ต่างจากการลบ ซึ่งใช้ deleted_at)"),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ล็อกอินสำเร็จล่าสุด (UTC)"),
                    failed_login_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0, comment: "จำนวนครั้งที่ใส่รหัสผ่านผิดติดต่อกัน ใช้ล็อกบัญชีเมื่อเกินกำหนด"),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่บัญชีถูกล็อกจนถึง ว่าง = ไม่ถูกล็อก"),
                    password_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่เปลี่ยนรหัสผ่านล่าสุด (UTC)"),
                    must_change_password = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false, comment: "บังคับเปลี่ยนรหัสผ่านเมื่อล็อกอินครั้งถัดไป"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่สร้างแถวนี้ (ว่างได้สำหรับข้อมูลที่ระบบสร้าง)"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่แก้ไขแถวนี้ล่าสุด"),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่ลบแถวนี้ (soft delete)"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่สร้างแถว (เก็บเป็น UTC)"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่แก้ไขล่าสุด (UTC)"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ลบแบบ soft delete ว่าง = ยังใช้งานอยู่")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_deleted_by", "deleted_by IS NULL OR deleted_at IS NOT NULL");
                    table.CheckConstraint("ck_users_failed_login_count", "failed_login_count >= 0");
                    table.ForeignKey(
                        name: "fk_users_master_departments_department_id",
                        column: x => x.department_id,
                        principalTable: "master_departments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_users_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_users_users_deleted_by",
                        column: x => x.deleted_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_users_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "ผู้ใช้ที่ล็อกอินเข้าระบบ");

            migrationBuilder.CreateTable(
                name: "master_menus",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสของแถว (UUID)"),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true, comment: "เมนูแม่ (FK master_menus.id) NULL = เมนูระดับบนสุด"),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "รหัสเมนูสำหรับอ้างอิงข้ามระบบ ไม่ซ้ำ ไม่เป็นค่าว่าง"),
                    name_th = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "ชื่อเมนูภาษาไทย"),
                    name_en = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "ชื่อเมนูภาษาอังกฤษ (ว่างได้)"),
                    route = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "path ของหน้าจอที่เมนูนี้เปิด ไม่ซ้ำ (นับเฉพาะเมนูที่ยังไม่ถูกลบ) ว่างได้เมื่อเป็นเมนูกลุ่มที่ไม่มีหน้าของตัวเอง"),
                    icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "ชื่อไอคอนที่แสดงข้างเมนู"),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0, comment: "ลำดับการแสดงภายใต้เมนูแม่เดียวกัน (น้อยก่อน)"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "ซ่อน/แสดงเมนูโดยไม่ต้องลบ"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่สร้างแถวนี้ (ว่างได้สำหรับข้อมูลที่ระบบสร้าง)"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่แก้ไขแถวนี้ล่าสุด"),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่ลบแถวนี้ (soft delete)"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่สร้างแถว (เก็บเป็น UTC)"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่แก้ไขล่าสุด (UTC)"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ลบแบบ soft delete ว่าง = ยังใช้งานอยู่")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_master_menus", x => x.id);
                    table.CheckConstraint("ck_master_menus_parent_not_self", "parent_id <> id");
                    table.ForeignKey(
                        name: "fk_master_menus_master_menus_parent_id",
                        column: x => x.parent_id,
                        principalTable: "master_menus",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_master_menus_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_master_menus_users_deleted_by",
                        column: x => x.deleted_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_master_menus_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "เมนูของระบบ");

            migrationBuilder.CreateTable(
                name: "password_reset_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสคำขอรีเซ็ตรหัสผ่าน (UUID)"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "ผู้ใช้ที่ขอรีเซ็ตรหัสผ่าน (FK users.id)"),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "ค่า hash ของโทเคนที่ส่งทางอีเมล ห้ามเก็บโทเคนจริง"),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "เวลาที่ลิงก์รีเซ็ตหมดอายุ (UTC)"),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ใช้โทเคนนี้แล้ว ว่าง = ยังไม่ถูกใช้"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่สร้างคำขอ (UTC)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_password_reset_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_password_reset_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "คำขอรีเซ็ตรหัสผ่าน (เก็บเฉพาะ hash ของโทเคน)");

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสโทเคน (UUID)"),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "ผู้ใช้เจ้าของโทเคน (FK users.id)"),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "ค่า hash ของ refresh token เก็บเฉพาะ hash ห้ามเก็บโทเคนจริง"),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "รหัสกลุ่มโทเคนที่หมุนเวียนต่อกันจากการล็อกอินครั้งเดียว ใช้ตรวจจับการใช้โทเคนซ้ำ"),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, comment: "เวลาที่โทเคนหมดอายุ (UTC)"),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่โทเคนถูกเพิกถอน ว่าง = ยังไม่ถูกเพิกถอน"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่ออกโทเคน (UTC)"),
                    created_ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true, comment: "IP ของผู้ที่ขอโทเคน"),
                    user_agent = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true, comment: "User-Agent ของอุปกรณ์/เบราว์เซอร์ที่ขอโทเคน")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "refresh token สำหรับต่ออายุการล็อกอิน (เก็บเฉพาะ hash)");

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()", comment: "รหัสของแถว (UUID)"),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, comment: "รหัสบทบาทสำหรับอ้างอิงในโค้ด ไม่ซ้ำ (นับเฉพาะแถวที่ยังไม่ถูกลบ)"),
                    name_th = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "ชื่อบทบาทที่แสดงบนหน้าจอ"),
                    name_en = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "ชื่อบทบาทในภาษาอังกฤษ"),
                    icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, comment: "ชื่อ icon ของบทบาท เช่น IconShieldCog (ว่างได้)"),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true, comment: "เปิด/ปิดบทบาทชั่วคราว FALSE = ผู้ใช้ที่มีบทบาทนี้ไม่ได้รับสิทธิ์จากบทบาทนี้"),
                    is_super_admin = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false, comment: "TRUE = ผู้ดูแลสูงสุด ผ่านการตรวจสิทธิ์ทุกอย่าง"),
                    is_system = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false, comment: "บทบาทที่ระบบสร้างให้ (seed) ห้ามแก้ไขหรือลบผ่านหน้าจอ"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่สร้างแถวนี้ (ว่างได้สำหรับข้อมูลที่ระบบสร้าง)"),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่แก้ไขแถวนี้ล่าสุด"),
                    deleted_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่ลบแถวนี้ (soft delete)"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่สร้างแถว (เก็บเป็น UTC)"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่แก้ไขล่าสุด (UTC)"),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, comment: "เวลาที่ลบแบบ soft delete ว่าง = ยังใช้งานอยู่")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_roles_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_roles_users_deleted_by",
                        column: x => x.deleted_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_roles_users_updated_by",
                        column: x => x.updated_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "บทบาทของผู้ใช้");

            migrationBuilder.CreateTable(
                name: "menu_permissions",
                columns: table => new
                {
                    menu_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "เมนูที่ถูกควบคุมสิทธิ์ (FK master_menus.id)"),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "สิทธิ์ที่ต้องมีเพื่อเห็นเมนูนี้ (FK permissions.id)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu_permissions", x => new { x.menu_id, x.permission_id });
                    table.ForeignKey(
                        name: "fk_menu_permissions_master_menus_menu_id",
                        column: x => x.menu_id,
                        principalTable: "master_menus",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_menu_permissions_permissions_permission_id",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "สิทธิ์ที่ใช้ควบคุมการเห็นเมนู");

            migrationBuilder.CreateTable(
                name: "permission_role",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "บทบาทที่ได้รับสิทธิ์ (FK roles.id)"),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "สิทธิ์ที่ถูกมอบให้บทบาท (FK permissions.id)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permission_role", x => new { x.role_id, x.permission_id });
                    table.ForeignKey(
                        name: "fk_permission_role_permissions_permission_id",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_permission_role_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "สิทธิ์ที่มอบให้บทบาท");

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "ผู้ใช้ที่ได้รับบทบาท (FK users.id)"),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false, comment: "บทบาทที่ถูกกำหนดให้ผู้ใช้ (FK roles.id)"),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true, comment: "ผู้ใช้ที่เป็นคนกำหนดบทบาทนี้ให้"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP", comment: "เวลาที่กำหนดบทบาท (UTC)")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_roles_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "บทบาทที่กำหนดให้ผู้ใช้");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_actor_user_id_created_at",
                table: "audit_logs",
                columns: new[] { "actor_user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_created_at",
                table: "audit_logs",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_audit_logs_entity_type_entity_id",
                table: "audit_logs",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_master_departments_code",
                table: "master_departments",
                column: "code",
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_master_departments_created_by",
                table: "master_departments",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_master_departments_deleted_by",
                table: "master_departments",
                column: "deleted_by");

            migrationBuilder.CreateIndex(
                name: "ix_master_departments_updated_by",
                table: "master_departments",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_master_menus_code",
                table: "master_menus",
                column: "code",
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_master_menus_created_by",
                table: "master_menus",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_master_menus_deleted_by",
                table: "master_menus",
                column: "deleted_by");

            migrationBuilder.CreateIndex(
                name: "ix_master_menus_parent_id",
                table: "master_menus",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_master_menus_route",
                table: "master_menus",
                column: "route",
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_master_menus_updated_by",
                table: "master_menus",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_menu_permissions_permission_id",
                table: "menu_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_token_hash",
                table: "password_reset_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_user_id",
                table: "password_reset_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_permission_role_permission_id",
                table: "permission_role",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "ix_permissions_code",
                table: "permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_expires_at",
                table: "refresh_tokens",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_family_id",
                table: "refresh_tokens",
                column: "family_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_token_hash",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_user_id",
                table: "refresh_tokens",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_roles_code",
                table: "roles",
                column: "code",
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_roles_created_by",
                table: "roles",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_roles_deleted_by",
                table: "roles",
                column: "deleted_by");

            migrationBuilder.CreateIndex(
                name: "ix_roles_updated_by",
                table: "roles",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_created_by",
                table: "user_roles",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_id",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_created_by",
                table: "users",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_users_deleted_by",
                table: "users",
                column: "deleted_by");

            migrationBuilder.CreateIndex(
                name: "ix_users_department_id",
                table: "users",
                column: "department_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_updated_by",
                table: "users",
                column: "updated_by");

            migrationBuilder.AddForeignKey(
                name: "fk_audit_logs_users_actor_user_id",
                table: "audit_logs",
                column: "actor_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_master_departments_users_created_by",
                table: "master_departments",
                column: "created_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_master_departments_users_deleted_by",
                table: "master_departments",
                column: "deleted_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_master_departments_users_updated_by",
                table: "master_departments",
                column: "updated_by",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_master_departments_users_created_by",
                table: "master_departments");

            migrationBuilder.DropForeignKey(
                name: "fk_master_departments_users_deleted_by",
                table: "master_departments");

            migrationBuilder.DropForeignKey(
                name: "fk_master_departments_users_updated_by",
                table: "master_departments");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "menu_permissions");

            migrationBuilder.DropTable(
                name: "password_reset_tokens");

            migrationBuilder.DropTable(
                name: "permission_role");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "master_menus");

            migrationBuilder.DropTable(
                name: "permissions");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "master_departments");
        }
    }
}
