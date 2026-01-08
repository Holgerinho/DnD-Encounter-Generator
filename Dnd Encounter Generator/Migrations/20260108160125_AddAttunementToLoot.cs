using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dnd_Encounter_Generator.Migrations
{
    /// <inheritdoc />
    public partial class AddAttunementToLoot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AttunementRequired",
                table: "LootItems",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttunementRequired",
                table: "LootItems");
        }
    }
}
