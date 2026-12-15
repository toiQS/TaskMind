using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskMind.InfrastructorLayer.Migrations
{
    /// <inheritdoc />
    public partial class AlignStorageFileVersionContracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StorageFiles_CurrentVersion",
                table: "StorageFiles");

            migrationBuilder.DropIndex(
                name: "IX_StorageFiles_RepositoryId_LocalFileId_Version",
                table: "StorageFiles");

            migrationBuilder.RenameColumn(
                name: "FileId",
                table: "StorageFiles",
                newName: "StorageObjectRef");

            migrationBuilder.AlterColumn<string>(
                name: "LocalFileId",
                table: "StorageFiles",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "StorageFiles",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Environment",
                table: "StorageFiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "UploadedByAccountId",
                table: "StorageFiles",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StorageFiles_CurrentVersion",
                table: "StorageFiles",
                columns: new[] { "RepositoryId", "Environment", "LocalFileId" },
                unique: true,
                filter: "\"IsHidden\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_StorageFiles_RepositoryId_Environment_LocalFileId_Version",
                table: "StorageFiles",
                columns: new[] { "RepositoryId", "Environment", "LocalFileId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StorageFiles_UploadedByAccountId",
                table: "StorageFiles",
                column: "UploadedByAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_StorageFiles_Accounts_UploadedByAccountId",
                table: "StorageFiles",
                column: "UploadedByAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StorageFiles_Accounts_UploadedByAccountId",
                table: "StorageFiles");

            migrationBuilder.DropIndex(
                name: "IX_StorageFiles_CurrentVersion",
                table: "StorageFiles");

            migrationBuilder.DropIndex(
                name: "IX_StorageFiles_RepositoryId_Environment_LocalFileId_Version",
                table: "StorageFiles");

            migrationBuilder.DropIndex(
                name: "IX_StorageFiles_UploadedByAccountId",
                table: "StorageFiles");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "StorageFiles");

            migrationBuilder.DropColumn(
                name: "Environment",
                table: "StorageFiles");

            migrationBuilder.DropColumn(
                name: "UploadedByAccountId",
                table: "StorageFiles");

            migrationBuilder.RenameColumn(
                name: "StorageObjectRef",
                table: "StorageFiles",
                newName: "FileId");

            migrationBuilder.AlterColumn<string>(
                name: "LocalFileId",
                table: "StorageFiles",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(2048)",
                oldMaxLength: 2048);

            migrationBuilder.CreateIndex(
                name: "IX_StorageFiles_CurrentVersion",
                table: "StorageFiles",
                columns: new[] { "RepositoryId", "LocalFileId" },
                unique: true,
                filter: "\"IsHidden\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_StorageFiles_RepositoryId_LocalFileId_Version",
                table: "StorageFiles",
                columns: new[] { "RepositoryId", "LocalFileId", "Version" },
                unique: true);
        }
    }
}
