using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskMind.InfrastructorLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddJobApplicationDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CoverLetter",
                table: "JobApplications",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResumeReference",
                table: "JobApplications",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "CanManageRecruitment",
                table: "Accounts",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CoverLetter",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "ResumeReference",
                table: "JobApplications");

            migrationBuilder.DropColumn(
                name: "CanManageRecruitment",
                table: "Accounts");
        }
    }
}
