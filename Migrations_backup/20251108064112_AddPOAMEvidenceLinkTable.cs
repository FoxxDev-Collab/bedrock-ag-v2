using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddPOAMEvidenceLinkTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "POAMEvidences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    POAMId = table.Column<int>(type: "INTEGER", nullable: false),
                    EvidenceFileId = table.Column<int>(type: "INTEGER", nullable: false),
                    LinkType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    LinkedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LinkedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_POAMEvidences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_POAMEvidences_EvidenceFiles_EvidenceFileId",
                        column: x => x.EvidenceFileId,
                        principalTable: "EvidenceFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_POAMEvidences_POAMs_POAMId",
                        column: x => x.POAMId,
                        principalTable: "POAMs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_POAMEvidences_EvidenceFileId",
                table: "POAMEvidences",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMEvidences_LinkedDate",
                table: "POAMEvidences",
                column: "LinkedDate");

            migrationBuilder.CreateIndex(
                name: "IX_POAMEvidences_LinkType",
                table: "POAMEvidences",
                column: "LinkType");

            migrationBuilder.CreateIndex(
                name: "IX_POAMEvidences_POAMId",
                table: "POAMEvidences",
                column: "POAMId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMEvidences_POAMId_EvidenceFileId",
                table: "POAMEvidences",
                columns: new[] { "POAMId", "EvidenceFileId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "POAMEvidences");
        }
    }
}
