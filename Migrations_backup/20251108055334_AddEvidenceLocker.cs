using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddEvidenceLocker : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvidenceFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OriginalFileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    StoredFileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    FilePath = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    FileSize = table.Column<long>(type: "INTEGER", nullable: false),
                    MimeType = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    FileExtension = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    FileHash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    Category = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Tags = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DeletedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    DeletedReason = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    UploadedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UploadedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    VersionNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    PreviousVersionId = table.Column<int>(type: "INTEGER", nullable: true),
                    DownloadCount = table.Column<int>(type: "INTEGER", nullable: false),
                    LastDownloadDate = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvidenceFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvidenceFiles_EvidenceFiles_PreviousVersionId",
                        column: x => x.PreviousVersionId,
                        principalTable: "EvidenceFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_Category",
                table: "EvidenceFiles",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_Category_IsDeleted",
                table: "EvidenceFiles",
                columns: new[] { "Category", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_FileHash",
                table: "EvidenceFiles",
                column: "FileHash");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_IsDeleted",
                table: "EvidenceFiles",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_IsDeleted_UploadedDate",
                table: "EvidenceFiles",
                columns: new[] { "IsDeleted", "UploadedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_OriginalFileName",
                table: "EvidenceFiles",
                column: "OriginalFileName");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_PreviousVersionId",
                table: "EvidenceFiles",
                column: "PreviousVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_UploadedBy",
                table: "EvidenceFiles",
                column: "UploadedBy");

            migrationBuilder.CreateIndex(
                name: "IX_EvidenceFiles_UploadedDate",
                table: "EvidenceFiles",
                column: "UploadedDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvidenceFiles");
        }
    }
}
