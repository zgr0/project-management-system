using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace project_management_system.Migrations
{
    /// <inheritdoc />
    public partial class AddUserUploadLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "MaxUploadSizeBytes",
                table: "Users",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxUploadSizeBytes",
                table: "Users");
        }
    }
}
