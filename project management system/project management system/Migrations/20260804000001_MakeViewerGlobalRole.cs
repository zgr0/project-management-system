using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace project_management_system.Migrations
{
    /// <inheritdoc />
    public partial class MakeViewerGlobalRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ProjectMemberRole.Viewer was int 1; convert existing rows to Member (int 0)
            migrationBuilder.Sql(@"UPDATE ""ProjectMembers"" SET ""Role"" = 0 WHERE ""Role"" = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
