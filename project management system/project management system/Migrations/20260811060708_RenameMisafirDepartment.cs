using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace project_management_system.Migrations
{
    /// <inheritdoc />
    public partial class RenameMisafirDepartment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // "Misafir" was renamed to "Diğer" in the Departments list; existing rows would
            // otherwise keep a value the register dropdown no longer offers.
            migrationBuilder.Sql(@"UPDATE ""Users"" SET ""Department"" = 'Diğer' WHERE ""Department"" = 'Misafir';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"UPDATE ""Users"" SET ""Department"" = 'Misafir' WHERE ""Department"" = 'Diğer';");
        }
    }
}
