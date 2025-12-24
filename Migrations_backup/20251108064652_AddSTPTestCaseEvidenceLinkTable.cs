using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddSTPTestCaseEvidenceLinkTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "STPTestCaseEvidences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    STPTestCaseId = table.Column<int>(type: "INTEGER", nullable: false),
                    EvidenceFileId = table.Column<int>(type: "INTEGER", nullable: false),
                    LinkType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    LinkedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LinkedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_STPTestCaseEvidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_STPTestCaseEvidences_EvidenceFiles_EvidenceFileId",
                        column: x => x.EvidenceFileId,
                        principalTable: "EvidenceFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_STPTestCaseEvidences_STPTestCases_STPTestCaseId",
                        column: x => x.STPTestCaseId,
                        principalTable: "STPTestCases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCaseEvidences_EvidenceFileId",
                table: "STPTestCaseEvidences",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCaseEvidences_LinkedDate",
                table: "STPTestCaseEvidences",
                column: "LinkedDate");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCaseEvidences_LinkType",
                table: "STPTestCaseEvidences",
                column: "LinkType");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCaseEvidences_STPTestCaseId",
                table: "STPTestCaseEvidences",
                column: "STPTestCaseId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCaseEvidences_STPTestCaseId_EvidenceFileId",
                table: "STPTestCaseEvidences",
                columns: new[] { "STPTestCaseId", "EvidenceFileId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "STPTestCaseEvidences");
        }
    }
}
