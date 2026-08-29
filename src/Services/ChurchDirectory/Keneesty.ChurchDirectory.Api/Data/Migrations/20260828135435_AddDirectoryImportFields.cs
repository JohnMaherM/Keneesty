using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Keneesty.ChurchDirectory.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDirectoryImportFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Churches_DioceseId_NormalizedName_NormalizedCity",
                table: "Churches");

            migrationBuilder.AddColumn<string>(
                name: "DirectoryCode",
                table: "Dioceses",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedCity",
                table: "Churches",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160);

            migrationBuilder.AlterColumn<Guid>(
                name: "DioceseId",
                table: "Churches",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<string>(
                name: "City",
                table: "Churches",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160);

            migrationBuilder.AddColumn<string>(
                name: "ChurchType",
                table: "Churches",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DirectoryCode",
                table: "Churches",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VerificationStatus",
                table: "Churches",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Dioceses_DirectoryCode",
                table: "Dioceses",
                column: "DirectoryCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Churches_DioceseId",
                table: "Churches",
                column: "DioceseId");

            migrationBuilder.CreateIndex(
                name: "IX_Churches_DirectoryCode",
                table: "Churches",
                column: "DirectoryCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Dioceses_DirectoryCode",
                table: "Dioceses");

            migrationBuilder.DropIndex(
                name: "IX_Churches_DioceseId",
                table: "Churches");

            migrationBuilder.DropIndex(
                name: "IX_Churches_DirectoryCode",
                table: "Churches");

            migrationBuilder.DropColumn(
                name: "DirectoryCode",
                table: "Dioceses");

            migrationBuilder.DropColumn(
                name: "ChurchType",
                table: "Churches");

            migrationBuilder.DropColumn(
                name: "DirectoryCode",
                table: "Churches");

            migrationBuilder.DropColumn(
                name: "VerificationStatus",
                table: "Churches");

            migrationBuilder.AlterColumn<string>(
                name: "NormalizedCity",
                table: "Churches",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "DioceseId",
                table: "Churches",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "City",
                table: "Churches",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Churches_DioceseId_NormalizedName_NormalizedCity",
                table: "Churches",
                columns: new[] { "DioceseId", "NormalizedName", "NormalizedCity" },
                unique: true);
        }
    }
}
