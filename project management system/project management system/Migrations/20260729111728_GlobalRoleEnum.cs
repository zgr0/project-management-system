using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace project_management_system.Migrations
{
    /// <inheritdoc />
    public partial class GlobalRoleEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""Users"" DROP COLUMN ""Role"";");
            migrationBuilder.Sql(@"ALTER TABLE ""Users"" ADD COLUMN ""Role"" integer NOT NULL DEFAULT 2;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"ALTER TABLE ""Users"" DROP COLUMN ""Role"";");
            migrationBuilder.Sql(@"ALTER TABLE ""Users"" ADD COLUMN ""Role"" text NOT NULL DEFAULT '';");
        }
    }
}
