using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddFKAssignmentsToPoamsMilestonesSTP : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssignedToTeamId",
                table: "STPTestCases",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedToUserId",
                table: "STPTestCases",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedToTeamId",
                table: "POAMs",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedToUserId",
                table: "POAMs",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssignedToTeamId",
                table: "Milestones",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedToUserId",
                table: "Milestones",
                type: "TEXT",
                maxLength: 256,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_AssignedToTeamId",
                table: "STPTestCases",
                column: "AssignedToTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_STPTestCases_AssignedToUserId",
                table: "STPTestCases",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_AssignedToTeamId",
                table: "POAMs",
                column: "AssignedToTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_POAMs_AssignedToUserId",
                table: "POAMs",
                column: "AssignedToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Milestones_AssignedToTeamId",
                table: "Milestones",
                column: "AssignedToTeamId");

            migrationBuilder.CreateIndex(
                name: "IX_Milestones_AssignedToUserId",
                table: "Milestones",
                column: "AssignedToUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Milestones_AspNetUsers_AssignedToUserId",
                table: "Milestones",
                column: "AssignedToUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Milestones_Teams_AssignedToTeamId",
                table: "Milestones",
                column: "AssignedToTeamId",
                principalTable: "Teams",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_POAMs_AspNetUsers_AssignedToUserId",
                table: "POAMs",
                column: "AssignedToUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_POAMs_Teams_AssignedToTeamId",
                table: "POAMs",
                column: "AssignedToTeamId",
                principalTable: "Teams",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_STPTestCases_AspNetUsers_AssignedToUserId",
                table: "STPTestCases",
                column: "AssignedToUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_STPTestCases_Teams_AssignedToTeamId",
                table: "STPTestCases",
                column: "AssignedToTeamId",
                principalTable: "Teams",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Milestones_AspNetUsers_AssignedToUserId",
                table: "Milestones");

            migrationBuilder.DropForeignKey(
                name: "FK_Milestones_Teams_AssignedToTeamId",
                table: "Milestones");

            migrationBuilder.DropForeignKey(
                name: "FK_POAMs_AspNetUsers_AssignedToUserId",
                table: "POAMs");

            migrationBuilder.DropForeignKey(
                name: "FK_POAMs_Teams_AssignedToTeamId",
                table: "POAMs");

            migrationBuilder.DropForeignKey(
                name: "FK_STPTestCases_AspNetUsers_AssignedToUserId",
                table: "STPTestCases");

            migrationBuilder.DropForeignKey(
                name: "FK_STPTestCases_Teams_AssignedToTeamId",
                table: "STPTestCases");

            migrationBuilder.DropIndex(
                name: "IX_STPTestCases_AssignedToTeamId",
                table: "STPTestCases");

            migrationBuilder.DropIndex(
                name: "IX_STPTestCases_AssignedToUserId",
                table: "STPTestCases");

            migrationBuilder.DropIndex(
                name: "IX_POAMs_AssignedToTeamId",
                table: "POAMs");

            migrationBuilder.DropIndex(
                name: "IX_POAMs_AssignedToUserId",
                table: "POAMs");

            migrationBuilder.DropIndex(
                name: "IX_Milestones_AssignedToTeamId",
                table: "Milestones");

            migrationBuilder.DropIndex(
                name: "IX_Milestones_AssignedToUserId",
                table: "Milestones");

            migrationBuilder.DropColumn(
                name: "AssignedToTeamId",
                table: "STPTestCases");

            migrationBuilder.DropColumn(
                name: "AssignedToUserId",
                table: "STPTestCases");

            migrationBuilder.DropColumn(
                name: "AssignedToTeamId",
                table: "POAMs");

            migrationBuilder.DropColumn(
                name: "AssignedToUserId",
                table: "POAMs");

            migrationBuilder.DropColumn(
                name: "AssignedToTeamId",
                table: "Milestones");

            migrationBuilder.DropColumn(
                name: "AssignedToUserId",
                table: "Milestones");
        }
    }
}
