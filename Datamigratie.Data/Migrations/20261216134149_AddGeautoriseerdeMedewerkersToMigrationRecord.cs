using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Datamigratie.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGeautoriseerdeMedewerkersToMigrationRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "GeautoriseerdVoorMedewerkers",
                table: "MigrationRecords",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<List<string>>(
                name: "GeautoriseerdeMedewerkers",
                table: "MigrationRecords",
                type: "text[]",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GeautoriseerdVoorMedewerkers",
                table: "MigrationRecords");

            migrationBuilder.DropColumn(
                name: "GeautoriseerdeMedewerkers",
                table: "MigrationRecords");
        }
    }
}
