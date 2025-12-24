using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageTypeToTeamMessage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "TeamMessages",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Type",
                table: "TeamMessages");
        }
    }
}
