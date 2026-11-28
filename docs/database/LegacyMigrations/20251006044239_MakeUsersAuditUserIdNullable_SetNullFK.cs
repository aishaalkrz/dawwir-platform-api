using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlatformJobsApi.Migrations
{
    /// <inheritdoc />
    public partial class MakeUsersAuditUserIdNullable_SetNullFK : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK__UsersAudi__user___0C85DE4D",
                table: "UsersAudit");

            migrationBuilder.AddForeignKey(
                name: "FK__UsersAudi__user___0C85DE4D",
                table: "UsersAudit",
                column: "user_id",
                principalTable: "Users",
                principalColumn: "user_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK__UsersAudi__user___0C85DE4D",
                table: "UsersAudit");

            migrationBuilder.AddForeignKey(
                name: "FK__UsersAudi__user___0C85DE4D",
                table: "UsersAudit",
                column: "user_id",
                principalTable: "Users",
                principalColumn: "user_id");
        }
    }
}
