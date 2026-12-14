using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Datamigratie.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddZaaktypeVersieToMigrationRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OzZaaktypeVersieId",
                table: "MigrationRecords",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SelectielijstJaar",
                table: "MigrationRecords",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OzZaaktypeVersieId",
                table: "MigrationRecords");

            migrationBuilder.DropColumn(
                name: "SelectielijstJaar",
                table: "MigrationRecords");
        }
    }
}
