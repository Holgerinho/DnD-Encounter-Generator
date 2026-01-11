using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dnd_Encounter_Generator.Migrations
{
    /// <inheritdoc />
    public partial class AddMonsterDescription : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Monsters",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Description",
                table: "Monsters");
        }
    }
}
