using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class UnifiedTaskBoardWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PercentComplete",
                table: "POAMs");

            migrationBuilder.AddColumn<string>(
                name: "TestResult",
                table: "STPTestCases",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionType",
                table: "SecurityTestPlans",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionType",
                table: "POAMs",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionType",
                table: "Milestones",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TestResult",
                table: "STPTestCases");

            migrationBuilder.DropColumn(
                name: "ResolutionType",
                table: "SecurityTestPlans");

            migrationBuilder.DropColumn(
                name: "ResolutionType",
                table: "POAMs");

            migrationBuilder.DropColumn(
                name: "ResolutionType",
                table: "Milestones");

            migrationBuilder.AddColumn<int>(
                name: "PercentComplete",
                table: "POAMs",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }
    }
}
