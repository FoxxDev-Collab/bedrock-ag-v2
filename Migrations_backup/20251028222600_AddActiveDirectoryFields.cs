using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BedrockAG.Migrations
{
    /// <inheritdoc />
    public partial class AddActiveDirectoryFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ActiveDirectoryDomain",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActiveDirectorySid",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DistinguishedName",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActiveDirectoryUser",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastActiveDirectorySync",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActiveDirectoryDomain",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ActiveDirectorySid",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "DistinguishedName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsActiveDirectoryUser",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LastActiveDirectorySync",
                table: "AspNetUsers");
        }
    }
}
