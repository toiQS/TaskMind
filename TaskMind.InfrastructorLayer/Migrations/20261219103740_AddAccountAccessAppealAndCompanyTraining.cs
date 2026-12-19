using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskMind.InfrastructorLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountAccessAppealAndCompanyTraining : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AccountAccessAppeals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountStatusAtSubmission = table.Column<int>(type: "integer", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    AppealStatus = table.Column<int>(type: "integer", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DecidedByAdminId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecisionReason = table.Column<string>(type: "text", nullable: true),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CreateAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdateAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountAccessAppeals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountAccessAppeals_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AccountAccessAppeals_Accounts_DecidedByAdminId",
                        column: x => x.DecidedByAdminId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CompanyTrainingPrograms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByStaffId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Topic = table.Column<string>(type: "text", nullable: false),
                    Requirements = table.Column<string>(type: "text", nullable: false),
                    WorkflowStatus = table.Column<int>(type: "integer", nullable: false),
                    SequenceNumber = table.Column<int>(type: "integer", nullable: true),
                    ReviewedByAdminId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewNote = table.Column<string>(type: "text", nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AssignedStaffId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CreateAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdateAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyTrainingPrograms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompanyTrainingPrograms_Accounts_AssignedStaffId",
                        column: x => x.AssignedStaffId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CompanyTrainingPrograms_Accounts_CreatedByStaffId",
                        column: x => x.CreatedByStaffId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanyTrainingPrograms_Accounts_ReviewedByAdminId",
                        column: x => x.ReviewedByAdminId,
                        principalTable: "Accounts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CompanyTrainingPrograms_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CompanyTrainingTask",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyTrainingProgramId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Requirement = table.Column<string>(type: "text", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanyTrainingTask", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompanyTrainingTask_CompanyTrainingPrograms_CompanyTraining~",
                        column: x => x.CompanyTrainingProgramId,
                        principalTable: "CompanyTrainingPrograms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CompanyTrainingTask_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountAccessAppeals_AccountId_AppealStatus",
                table: "AccountAccessAppeals",
                columns: new[] { "AccountId", "AppealStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_AccountAccessAppeals_DecidedByAdminId",
                table: "AccountAccessAppeals",
                column: "DecidedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_AccountAccessAppeals_SubmittedAtUtc",
                table: "AccountAccessAppeals",
                column: "SubmittedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTrainingPrograms_AssignedStaffId",
                table: "CompanyTrainingPrograms",
                column: "AssignedStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTrainingPrograms_CompanyId_SequenceNumber",
                table: "CompanyTrainingPrograms",
                columns: new[] { "CompanyId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTrainingPrograms_CompanyId_WorkflowStatus",
                table: "CompanyTrainingPrograms",
                columns: new[] { "CompanyId", "WorkflowStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTrainingPrograms_CreatedByStaffId",
                table: "CompanyTrainingPrograms",
                column: "CreatedByStaffId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTrainingPrograms_ReviewedByAdminId",
                table: "CompanyTrainingPrograms",
                column: "ReviewedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTrainingTask_CompanyTrainingProgramId",
                table: "CompanyTrainingTask",
                column: "CompanyTrainingProgramId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanyTrainingTask_ProjectId",
                table: "CompanyTrainingTask",
                column: "ProjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountAccessAppeals");

            migrationBuilder.DropTable(
                name: "CompanyTrainingTask");

            migrationBuilder.DropTable(
                name: "CompanyTrainingPrograms");
        }
    }
}
