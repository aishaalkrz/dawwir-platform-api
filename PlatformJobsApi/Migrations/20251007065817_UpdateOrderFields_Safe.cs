using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlatformJobsApi.Migrations
{
    /// <inheritdoc />
    public partial class UpdateOrderFields_Safe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 0) إسقاط قيود/فهارس قديمة (كما عندك)
            migrationBuilder.DropForeignKey(
                name: "FK__Orders__job_id__6D0D32F4",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK__Orders__user_id__6E01572D",
                table: "Orders");

            migrationBuilder.DropPrimaryKey(
                name: "PK__Orders__4659622998E48694",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_job_id",
                table: "Orders");

            // 1) submitted_at -> datetimeoffset + default مناسب
            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "submitted_at",
                table: "Orders",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSDATETIMEOFFSET()", // ممكن تتركيها SYSUTCDATETIME() لو تفضّليه
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "(sysutcdatetime())");

            // 2) الأعمدة الجديدة — company_id كـ NULLABLE أولًا (بدون DEFAULT 0)
            migrationBuilder.AddColumn<int>(
                name: "company_id",
                table: "Orders",
                type: "int",
                nullable: true); // <-- مهم

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "hired_at",
                table: "Orders",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "hired_for_job_id",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "interview_at",
                table: "Orders",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "note",
                table: "Orders",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            // 3) AK على Jobs لدعم الـ FK المركّب (لو غير موجود)
            migrationBuilder.AddUniqueConstraint(
                name: "AK_Jobs_JobId_CompanyId",
                table: "Jobs",
                columns: new[] { "job_id", "company_id" });

            // 4) تعبئة company_id رجعياً من Jobs
            migrationBuilder.Sql(@"
UPDATE o
SET o.company_id = j.company_id
FROM dbo.Orders o
JOIN dbo.Jobs j ON j.job_id = o.job_id
WHERE o.company_id IS NULL;
");

            // (اختياري) تنظيف أي Orders يتيمة (job_id لا يطابق Jobs)
            migrationBuilder.Sql(@"
DELETE o
FROM dbo.Orders o
LEFT JOIN dbo.Jobs j ON j.job_id = o.job_id
WHERE j.job_id IS NULL;
");

            // 5) company_id يصير NOT NULL الآن بعد التعبئة
            migrationBuilder.AlterColumn<int>(
                name: "company_id",
                table: "Orders",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 6) مفاتيح وفهارس
            migrationBuilder.AddPrimaryKey(
                name: "PK_Orders",
                table: "Orders",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_CompanyId",
                table: "Orders",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_hired_for_job_id",
                table: "Orders",
                column: "hired_for_job_id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_job_id_company_id",
                table: "Orders",
                columns: new[] { "job_id", "company_id" });

            // 7) FKs
            migrationBuilder.AddForeignKey(
                name: "FK_Orders_HiredForJob",
                table: "Orders",
                column: "hired_for_job_id",
                principalTable: "Jobs",
                principalColumn: "job_id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Jobs_JobId_CompanyId",
                table: "Orders",
                columns: new[] { "job_id", "company_id" },
                principalTable: "Jobs",
                principalColumns: new[] { "job_id", "company_id" },
                onDelete: ReferentialAction.Cascade);

            // ملاحظة: اختاري سلوك حذف مستخدم ↔ أوامر حسب ما تريدين
            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Users_UserId",
                table: "Orders",
                column: "user_id",
                principalTable: "Users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Restrict); // أو Cascade إذا مناسب لعملك
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_HiredForJob",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Jobs_JobId_CompanyId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Users_UserId",
                table: "Orders");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Orders",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_CompanyId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_hired_for_job_id",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_job_id_company_id",
                table: "Orders");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Jobs_JobId_CompanyId",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "company_id",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "hired_at",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "hired_for_job_id",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "interview_at",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "note",
                table: "Orders");

            migrationBuilder.AlterColumn<DateTime>(
                name: "submitted_at",
                table: "Orders",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "(sysutcdatetime())",
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset",
                oldDefaultValueSql: "(sysutcdatetime())");

            migrationBuilder.AddPrimaryKey(
                name: "PK__Orders__4659622998E48694",
                table: "Orders",
                column: "order_id");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_job_id",
                table: "Orders",
                column: "job_id");

            migrationBuilder.AddForeignKey(
                name: "FK__Orders__job_id__6D0D32F4",
                table: "Orders",
                column: "job_id",
                principalTable: "Jobs",
                principalColumn: "job_id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK__Orders__user_id__6E01572D",
                table: "Orders",
                column: "user_id",
                principalTable: "Users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
