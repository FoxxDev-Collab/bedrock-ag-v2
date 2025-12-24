using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddTeamChannelsAndUpdateMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "LicenseCost",
                table: "SoftwareInstallations",
                type: "REAL",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            // Step 1: Drop existing TeamMessages table if it exists (no data preservation needed)
            migrationBuilder.Sql(@"
                DROP TABLE IF EXISTS TeamMessages;
            ");

            // Step 2: Create TeamChannels table
            migrationBuilder.CreateTable(
                name: "TeamChannels",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TeamId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    IsDefault = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ModifiedBy = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamChannels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeamChannels_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Step 2.5: Create default "General" channel for all existing teams
            migrationBuilder.Sql(@"
                INSERT INTO TeamChannels (TeamId, Name, Description, IsDefault, CreatedDate, CreatedBy, IsActive)
                SELECT
                    Id,
                    'General',
                    'Main team discussion channel',
                    1,
                    datetime('now'),
                    'System',
                    1
                FROM Teams;
            ");

            // Step 3: Create TeamMessages table with ChannelId
            migrationBuilder.CreateTable(
                name: "TeamMessages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TeamId = table.Column<int>(type: "INTEGER", nullable: false),
                    ChannelId = table.Column<int>(type: "INTEGER", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                    Content = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ModifiedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsEdited = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    ReferencedEntityType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    ReferencedEntityId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeamMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeamMessages_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamMessages_TeamChannels_ChannelId",
                        column: x => x.ChannelId,
                        principalTable: "TeamChannels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeamMessages_Teams_TeamId",
                        column: x => x.TeamId,
                        principalTable: "Teams",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TeamChannels_IsActive",
                table: "TeamChannels",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_TeamChannels_IsDefault",
                table: "TeamChannels",
                column: "IsDefault");

            migrationBuilder.CreateIndex(
                name: "IX_TeamChannels_TeamId",
                table: "TeamChannels",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamChannels_TeamId_IsActive",
                table: "TeamChannels",
                columns: new[] { "TeamId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_TeamMessages_ChannelId",
                table: "TeamMessages",
                column: "ChannelId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMessages_ChannelId_CreatedDate",
                table: "TeamMessages",
                columns: new[] { "ChannelId", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TeamMessages_CreatedDate",
                table: "TeamMessages",
                column: "CreatedDate");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMessages_IsDeleted",
                table: "TeamMessages",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMessages_TeamId",
                table: "TeamMessages",
                column: "TeamId");

            migrationBuilder.CreateIndex(
                name: "IX_TeamMessages_TeamId_CreatedDate",
                table: "TeamMessages",
                columns: new[] { "TeamId", "CreatedDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TeamMessages_UserId",
                table: "TeamMessages",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TeamMessages");

            migrationBuilder.DropTable(
                name: "TeamChannels");

            migrationBuilder.AlterColumn<decimal>(
                name: "LicenseCost",
                table: "SoftwareInstallations",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "REAL",
                oldNullable: true);
        }
    }
}
