using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationVersionTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplicationVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Version = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    DeployedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DeployedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    MigrationVersion = table.Column<string>(type: "TEXT", maxLength: 255, nullable: true),
                    ReleaseNotes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    IsCurrent = table.Column<bool>(type: "INTEGER", nullable: false),
                    BuildNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    InstallationType = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationVersions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationVersions_DeployedDate",
                table: "ApplicationVersions",
                column: "DeployedDate");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationVersions_IsCurrent",
                table: "ApplicationVersions",
                column: "IsCurrent");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationVersions_Version",
                table: "ApplicationVersions",
                column: "Version");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationVersions_Version_IsCurrent",
                table: "ApplicationVersions",
                columns: new[] { "Version", "IsCurrent" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationVersions");
        }
    }
}
