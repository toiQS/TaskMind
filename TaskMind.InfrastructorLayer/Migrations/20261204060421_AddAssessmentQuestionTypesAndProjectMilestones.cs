using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskMind.InfrastructorLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddAssessmentQuestionTypesAndProjectMilestones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Companies_CompanyId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Companies_Staff_CompanyId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Schools_SchoolId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Schools_Student_SchoolId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Schools_Teacher_SchoolId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Course_Accounts_TeacherId",
                table: "Course");

            migrationBuilder.DropForeignKey(
                name: "FK_Course_Schools_SchoolId",
                table: "Course");

            migrationBuilder.DropForeignKey(
                name: "FK_UserSkillRecord_SkillProfiles_SkillProfileId",
                table: "UserSkillRecord");

            migrationBuilder.DropTable(
                name: "TestQuestion");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UserSkillRecord",
                table: "UserSkillRecord");

            migrationBuilder.DropIndex(
                name: "IX_UserSkillRecord_SkillProfileId",
                table: "UserSkillRecord");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Course",
                table: "Course");

            migrationBuilder.RenameTable(
                name: "UserSkillRecord",
                newName: "UserSkillRecords");

            migrationBuilder.RenameTable(
                name: "Course",
                newName: "Courses");

            migrationBuilder.RenameIndex(
                name: "IX_Course_TeacherId",
                table: "Courses",
                newName: "IX_Courses_TeacherId");

            migrationBuilder.RenameIndex(
                name: "IX_Course_SchoolId_TeacherId",
                table: "Courses",
                newName: "IX_Courses_SchoolId_TeacherId");

            migrationBuilder.AddColumn<string>(
                name: "Feedback",
                table: "Submissions",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "GradedByAccountId",
                table: "Submissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "SelectedOptionIndex",
                table: "SubmissionAnswer",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "TextAnswer",
                table: "SubmissionAnswer",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<Guid>(
                name: "SkillProfileId",
                table: "UserSkillRecords",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_UserSkillRecords",
                table: "UserSkillRecords",
                columns: new[] { "SkillProfileId", "Id" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_Courses",
                table: "Courses",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "ChatMembers",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChatId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMembers", x => new { x.ChatId, x.AccountId });
                    table.ForeignKey(
                        name: "FK_ChatMembers_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChatMembers_Chats_ChatId",
                        column: x => x.ChatId,
                        principalTable: "Chats",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseStudents",
                columns: table => new
                {
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseStudents", x => new { x.CourseId, x.StudentId });
                    table.ForeignKey(
                        name: "FK_CourseStudents_Accounts_StudentId",
                        column: x => x.StudentId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseStudents_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobPostingSkills",
                columns: table => new
                {
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobPostingSkills", x => new { x.JobPostingId, x.SkillId });
                    table.ForeignKey(
                        name: "FK_JobPostingSkills_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobPostingSkills_Skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectCourses",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    CourseId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectCourses", x => new { x.ProjectId, x.CourseId });
                    table.ForeignKey(
                        name: "FK_ProjectCourses_Courses_CourseId",
                        column: x => x.CourseId,
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectCourses_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProjectMilestone",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    CreateAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdateAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectMilestone", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectMilestone_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RelatedSkills",
                columns: table => new
                {
                    SkillId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillOwnerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RelatedSkills", x => new { x.SkillOwnerId, x.SkillId });
                    table.ForeignKey(
                        name: "FK_RelatedSkills_Skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RelatedSkills_Skills_SkillOwnerId",
                        column: x => x.SkillOwnerId,
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubmissionFile",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionAnswerId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "text", nullable: false),
                    StorageRef = table.Column<string>(type: "text", nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubmissionFile", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubmissionFile_SubmissionAnswer_SubmissionAnswerId",
                        column: x => x.SubmissionAnswerId,
                        principalTable: "SubmissionAnswer",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TestQuestions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Prompt = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Option0 = table.Column<string>(type: "text", nullable: false),
                    Option1 = table.Column<string>(type: "text", nullable: false),
                    Option2 = table.Column<string>(type: "text", nullable: false),
                    Option3 = table.Column<string>(type: "text", nullable: false),
                    OptionCount = table.Column<int>(type: "integer", nullable: false),
                    CorrectOptionIndex = table.Column<int>(type: "integer", nullable: false),
                    Points = table.Column<decimal>(type: "numeric", nullable: false),
                    TestPaperId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestQuestions_TestPapers_TestPaperId",
                        column: x => x.TestPaperId,
                        principalTable: "TestPapers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserSkillEndorsements",
                columns: table => new
                {
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    SkillProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserSkillRecordId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSkillEndorsements", x => new { x.SkillProfileId, x.UserSkillRecordId, x.AccountId });
                    table.ForeignKey(
                        name: "FK_UserSkillEndorsements_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserSkillEndorsements_UserSkillRecords_SkillProfileId_UserS~",
                        columns: x => new { x.SkillProfileId, x.UserSkillRecordId },
                        principalTable: "UserSkillRecords",
                        principalColumns: new[] { "SkillProfileId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectMilestoneRequirement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MilestoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "text", nullable: false),
                    Weight = table.Column<int>(type: "integer", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    AssigneeAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectMilestoneId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectMilestoneRequirement", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectMilestoneRequirement_ProjectMilestone_ProjectMilesto~",
                        column: x => x.ProjectMilestoneId,
                        principalTable: "ProjectMilestone",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionAnswer_QuestionId",
                table: "SubmissionAnswer",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_RevisionReviews_ReviewerAccountId",
                table: "RevisionReviews",
                column: "ReviewerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_RevisionPromotions_ResponsibleAccountId",
                table: "RevisionPromotions",
                column: "ResponsibleAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRevisions_AuthorAccountId",
                table: "ProjectRevisions",
                column: "AuthorAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectRevisions_RedactedByAccountId",
                table: "ProjectRevisions",
                column: "RedactedByAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_LocalProjectWorkspaces_AccountId",
                table: "LocalProjectWorkspaces",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_AdminSchool_LinkedUserId",
                table: "Accounts",
                column: "AdminSchool_LinkedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_LinkedUserId",
                table: "Accounts",
                column: "LinkedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserSkillRecords_SkillId",
                table: "UserSkillRecords",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMembers_AccountId",
                table: "ChatMembers",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseStudents_StudentId",
                table: "CourseStudents",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "IX_JobPostingSkills_SkillId",
                table: "JobPostingSkills",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectCourses_CourseId",
                table: "ProjectCourses",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectMilestone_ProjectId",
                table: "ProjectMilestone",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectMilestoneRequirement_ProjectMilestoneId",
                table: "ProjectMilestoneRequirement",
                column: "ProjectMilestoneId");

            migrationBuilder.CreateIndex(
                name: "IX_RelatedSkills_SkillId",
                table: "RelatedSkills",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionFile_SubmissionAnswerId",
                table: "SubmissionFile",
                column: "SubmissionAnswerId");

            migrationBuilder.CreateIndex(
                name: "IX_TestQuestions_TestPaperId",
                table: "TestQuestions",
                column: "TestPaperId");

            migrationBuilder.CreateIndex(
                name: "IX_UserSkillEndorsements_AccountId",
                table: "UserSkillEndorsements",
                column: "AccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Accounts_AdminSchool_LinkedUserId",
                table: "Accounts",
                column: "AdminSchool_LinkedUserId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Accounts_LinkedUserId",
                table: "Accounts",
                column: "LinkedUserId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Accounts_Staff_LinkedUserId",
                table: "Accounts",
                column: "Staff_LinkedUserId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Accounts_Student_LinkedUserId",
                table: "Accounts",
                column: "Student_LinkedUserId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Accounts_Teacher_LinkedUserId",
                table: "Accounts",
                column: "Teacher_LinkedUserId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Companies_CompanyId",
                table: "Accounts",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Companies_Staff_CompanyId",
                table: "Accounts",
                column: "Staff_CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Schools_SchoolId",
                table: "Accounts",
                column: "SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Schools_Student_SchoolId",
                table: "Accounts",
                column: "Student_SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Schools_Teacher_SchoolId",
                table: "Accounts",
                column: "Teacher_SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_audit_trails_Accounts_UserId",
                table: "audit_trails",
                column: "UserId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Accounts_TeacherId",
                table: "Courses",
                column: "TeacherId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Schools_SchoolId",
                table: "Courses",
                column: "SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LocalProjectWorkspaces_Accounts_AccountId",
                table: "LocalProjectWorkspaces",
                column: "AccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectRevisions_Accounts_AuthorAccountId",
                table: "ProjectRevisions",
                column: "AuthorAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectRevisions_Accounts_RedactedByAccountId",
                table: "ProjectRevisions",
                column: "RedactedByAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RevisionPromotions_Accounts_ResponsibleAccountId",
                table: "RevisionPromotions",
                column: "ResponsibleAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RevisionReviews_Accounts_ReviewerAccountId",
                table: "RevisionReviews",
                column: "ReviewerAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SubmissionAnswer_TestQuestions_QuestionId",
                table: "SubmissionAnswer",
                column: "QuestionId",
                principalTable: "TestQuestions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UserSkillRecords_SkillProfiles_SkillProfileId",
                table: "UserSkillRecords",
                column: "SkillProfileId",
                principalTable: "SkillProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UserSkillRecords_Skills_SkillId",
                table: "UserSkillRecords",
                column: "SkillId",
                principalTable: "Skills",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Accounts_AdminSchool_LinkedUserId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Accounts_LinkedUserId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Accounts_Staff_LinkedUserId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Accounts_Student_LinkedUserId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Accounts_Teacher_LinkedUserId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Companies_CompanyId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Companies_Staff_CompanyId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Schools_SchoolId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Schools_Student_SchoolId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Schools_Teacher_SchoolId",
                table: "Accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_audit_trails_Accounts_UserId",
                table: "audit_trails");

            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Accounts_TeacherId",
                table: "Courses");

            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Schools_SchoolId",
                table: "Courses");

            migrationBuilder.DropForeignKey(
                name: "FK_LocalProjectWorkspaces_Accounts_AccountId",
                table: "LocalProjectWorkspaces");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectRevisions_Accounts_AuthorAccountId",
                table: "ProjectRevisions");

            migrationBuilder.DropForeignKey(
                name: "FK_ProjectRevisions_Accounts_RedactedByAccountId",
                table: "ProjectRevisions");

            migrationBuilder.DropForeignKey(
                name: "FK_RevisionPromotions_Accounts_ResponsibleAccountId",
                table: "RevisionPromotions");

            migrationBuilder.DropForeignKey(
                name: "FK_RevisionReviews_Accounts_ReviewerAccountId",
                table: "RevisionReviews");

            migrationBuilder.DropForeignKey(
                name: "FK_SubmissionAnswer_TestQuestions_QuestionId",
                table: "SubmissionAnswer");

            migrationBuilder.DropForeignKey(
                name: "FK_UserSkillRecords_SkillProfiles_SkillProfileId",
                table: "UserSkillRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_UserSkillRecords_Skills_SkillId",
                table: "UserSkillRecords");

            migrationBuilder.DropTable(
                name: "ChatMembers");

            migrationBuilder.DropTable(
                name: "CourseStudents");

            migrationBuilder.DropTable(
                name: "JobPostingSkills");

            migrationBuilder.DropTable(
                name: "ProjectCourses");

            migrationBuilder.DropTable(
                name: "ProjectMilestoneRequirement");

            migrationBuilder.DropTable(
                name: "RelatedSkills");

            migrationBuilder.DropTable(
                name: "SubmissionFile");

            migrationBuilder.DropTable(
                name: "TestQuestions");

            migrationBuilder.DropTable(
                name: "UserSkillEndorsements");

            migrationBuilder.DropTable(
                name: "ProjectMilestone");

            migrationBuilder.DropIndex(
                name: "IX_SubmissionAnswer_QuestionId",
                table: "SubmissionAnswer");

            migrationBuilder.DropIndex(
                name: "IX_RevisionReviews_ReviewerAccountId",
                table: "RevisionReviews");

            migrationBuilder.DropIndex(
                name: "IX_RevisionPromotions_ResponsibleAccountId",
                table: "RevisionPromotions");

            migrationBuilder.DropIndex(
                name: "IX_ProjectRevisions_AuthorAccountId",
                table: "ProjectRevisions");

            migrationBuilder.DropIndex(
                name: "IX_ProjectRevisions_RedactedByAccountId",
                table: "ProjectRevisions");

            migrationBuilder.DropIndex(
                name: "IX_LocalProjectWorkspaces_AccountId",
                table: "LocalProjectWorkspaces");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_AdminSchool_LinkedUserId",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_LinkedUserId",
                table: "Accounts");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UserSkillRecords",
                table: "UserSkillRecords");

            migrationBuilder.DropIndex(
                name: "IX_UserSkillRecords_SkillId",
                table: "UserSkillRecords");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Courses",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "Feedback",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "GradedByAccountId",
                table: "Submissions");

            migrationBuilder.DropColumn(
                name: "TextAnswer",
                table: "SubmissionAnswer");

            migrationBuilder.RenameTable(
                name: "UserSkillRecords",
                newName: "UserSkillRecord");

            migrationBuilder.RenameTable(
                name: "Courses",
                newName: "Course");

            migrationBuilder.RenameIndex(
                name: "IX_Courses_TeacherId",
                table: "Course",
                newName: "IX_Course_TeacherId");

            migrationBuilder.RenameIndex(
                name: "IX_Courses_SchoolId_TeacherId",
                table: "Course",
                newName: "IX_Course_SchoolId_TeacherId");

            migrationBuilder.AlterColumn<int>(
                name: "SelectedOptionIndex",
                table: "SubmissionAnswer",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "SkillProfileId",
                table: "UserSkillRecord",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UserSkillRecord",
                table: "UserSkillRecord",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Course",
                table: "Course",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "TestQuestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrectOptionIndex = table.Column<int>(type: "integer", nullable: false),
                    Option0 = table.Column<string>(type: "text", nullable: false),
                    Option1 = table.Column<string>(type: "text", nullable: false),
                    Option2 = table.Column<string>(type: "text", nullable: false),
                    Option3 = table.Column<string>(type: "text", nullable: false),
                    Points = table.Column<decimal>(type: "numeric", nullable: false),
                    Prompt = table.Column<string>(type: "text", nullable: false),
                    TestPaperId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestQuestion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestQuestion_TestPapers_TestPaperId",
                        column: x => x.TestPaperId,
                        principalTable: "TestPapers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserSkillRecord_SkillProfileId",
                table: "UserSkillRecord",
                column: "SkillProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_TestQuestion_TestPaperId",
                table: "TestQuestion",
                column: "TestPaperId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Companies_CompanyId",
                table: "Accounts",
                column: "CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Companies_Staff_CompanyId",
                table: "Accounts",
                column: "Staff_CompanyId",
                principalTable: "Companies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Schools_SchoolId",
                table: "Accounts",
                column: "SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Schools_Student_SchoolId",
                table: "Accounts",
                column: "Student_SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Schools_Teacher_SchoolId",
                table: "Accounts",
                column: "Teacher_SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Course_Accounts_TeacherId",
                table: "Course",
                column: "TeacherId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Course_Schools_SchoolId",
                table: "Course",
                column: "SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UserSkillRecord_SkillProfiles_SkillProfileId",
                table: "UserSkillRecord",
                column: "SkillProfileId",
                principalTable: "SkillProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
