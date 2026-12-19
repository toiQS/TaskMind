using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskMind.InfrastructorLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddStaffDepartmentRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DepartmentRole",
                table: "Accounts",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE \"Accounts\" SET \"DepartmentRole\" = CASE WHEN \"CanManageRecruitment\" THEN 2 ELSE 0 END WHERE \"Discriminator\" = 'Staff'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DepartmentRole",
                table: "Accounts");
        }
    }
}
