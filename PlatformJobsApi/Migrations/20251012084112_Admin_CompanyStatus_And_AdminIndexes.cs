using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlatformJobsApi.Migrations
{
    /// <inheritdoc />
    public partial class Admin_CompanyStatus_And_AdminIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "company_status",
                table: "Companies",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_Submitted",
                table: "Orders",
                columns: new[] { "order_status", "submitted_at" });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_Status_PostedAt",
                table: "Jobs",
                columns: new[] { "job_status", "posted_at" });

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Status_Name",
                table: "Companies",
                columns: new[] { "company_status", "company_name" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_Submitted",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_Status_PostedAt",
                table: "Jobs");

            migrationBuilder.DropIndex(
                name: "IX_Companies_Status_Name",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "company_status",
                table: "Companies");
        }
    }
}
