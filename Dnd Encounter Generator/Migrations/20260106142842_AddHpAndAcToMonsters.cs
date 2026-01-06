using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dnd_Encounter_Generator.Migrations
{
    /// <inheritdoc />
    public partial class AddHpAndAcToMonsters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AC",
                table: "Monsters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "HP",
                table: "Monsters",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AC",
                table: "Monsters");

            migrationBuilder.DropColumn(
                name: "HP",
                table: "Monsters");
        }
    }
}
