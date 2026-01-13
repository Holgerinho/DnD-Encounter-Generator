using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dnd_Encounter_Generator.Migrations
{
    /// <inheritdoc />
    public partial class AddIsOfficialFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOfficial",
                table: "Monsters",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsOfficial",
                table: "LootItems",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsOfficial",
                table: "Monsters");

            migrationBuilder.DropColumn(
                name: "IsOfficial",
                table: "LootItems");
        }
    }
}
