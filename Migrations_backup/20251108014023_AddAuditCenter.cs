using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditCenter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AuditEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Category = table.Column<int>(type: "INTEGER", nullable: false),
                    EventDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Source = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    User = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Resource = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    IsSuccess = table.Column<bool>(type: "INTEGER", nullable: false),
                    Severity = table.Column<int>(type: "INTEGER", nullable: false),
                    IpAddress = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    HostName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Command = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    OldValue = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    NewValue = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    ImpactNotes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    RemediationNotes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                    FollowUpRequired = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_Category",
                table: "AuditEvents",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_Category_EventDate",
                table: "AuditEvents",
                columns: new[] { "Category", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_Category_Severity",
                table: "AuditEvents",
                columns: new[] { "Category", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_CreatedBy",
                table: "AuditEvents",
                column: "CreatedBy");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_EventDate",
                table: "AuditEvents",
                column: "EventDate");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_EventDate_Severity",
                table: "AuditEvents",
                columns: new[] { "EventDate", "Severity" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_IsSuccess",
                table: "AuditEvents",
                column: "IsSuccess");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEvents_Severity",
                table: "AuditEvents",
                column: "Severity");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditEvents");
        }
    }
}
